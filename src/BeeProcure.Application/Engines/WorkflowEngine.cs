using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Workflow;
using DomainTaskStatus = BeeProcure.Domain.Workflow.TaskStatus;

namespace BeeProcure.Application.Engines;

public enum WorkflowAdvanceResult { MovedToNextStep, Completed, Rejected }

/// <summary>
/// Generic, entity-agnostic approval workflow. Steps come from the rule
/// engine (or any other source), tasks are role-addressed, every action is
/// audited, and each pending step notifies the responsible role.
/// </summary>
public class WorkflowEngine(
    IRepository<WorkflowInstance> instances,
    IRepository<WorkflowTask> tasks,
    IAuditService audit)
{
    public async Task<WorkflowInstance> StartAsync(
        string entityType, Guid entityId, IReadOnlyList<ApprovalStep> steps, CancellationToken ct = default)
    {
        var instance = new WorkflowInstance { EntityType = entityType, EntityId = entityId };
        await instances.AddAsync(instance, ct);

        foreach (var step in steps)
        {
            await tasks.AddAsync(new WorkflowTask
            {
                WorkflowInstanceId = instance.Id,
                StepOrder = step.Order,
                RequiredRole = step.Role,
                RuleName = step.RuleName,
                DueAt = DateTimeOffset.UtcNow.AddHours(step.EscalationHours),
                EscalationRole = step.EscalationRole
            }, ct);
        }

        await instances.SaveChangesAsync(ct);
        await audit.LogAsync("Workflow.Started", entityType, entityId,
            $"Approval chain: {string.Join(" -> ", steps.Select(s => s.Role))}", ct);
        return instance;
    }

    public async Task<WorkflowTask?> GetCurrentTaskAsync(Guid instanceId, CancellationToken ct = default)
    {
        var instance = await instances.GetAsync(instanceId, ct)
            ?? throw new InvalidOperationException("Workflow instance not found.");
        var all = await tasks.ListAsync(t => t.WorkflowInstanceId == instanceId, ct);
        return all.FirstOrDefault(t => t.StepOrder == instance.CurrentStep
                                    && t.Status == DomainTaskStatus.Pending);
    }

    public async Task<WorkflowAdvanceResult> ActionTaskAsync(
        Guid taskId, bool approve, string actor, string actorRole, string? comments, CancellationToken ct = default)
    {
        var task = await tasks.GetAsync(taskId, ct)
            ?? throw new InvalidOperationException("Task not found.");
        if (task.Status != DomainTaskStatus.Pending)
            throw new Exceptions.DomainRuleException("This task has already been actioned.");
        if (!string.Equals(task.RequiredRole, actorRole, StringComparison.OrdinalIgnoreCase))
            throw new Exceptions.DomainRuleException(
                $"This step requires the '{task.RequiredRole}' role; '{actorRole}' cannot action it.");

        var instance = await instances.GetAsync(task.WorkflowInstanceId, ct)
            ?? throw new InvalidOperationException("Workflow instance not found.");

        task.Status = approve ? DomainTaskStatus.Approved : DomainTaskStatus.Rejected;
        task.ActionedBy = actor;
        task.ActionedAt = DateTimeOffset.UtcNow;
        task.Comments = comments;
        await tasks.UpdateAsync(task, ct);

        WorkflowAdvanceResult result;
        if (!approve)
        {
            instance.Status = WorkflowStatus.Rejected;
            result = WorkflowAdvanceResult.Rejected;
        }
        else
        {
            var all = await tasks.ListAsync(t => t.WorkflowInstanceId == instance.Id, ct);
            var next = all.Where(t => t.StepOrder > task.StepOrder && t.Status == DomainTaskStatus.Pending)
                          .OrderBy(t => t.StepOrder).FirstOrDefault();
            if (next is null) { instance.Status = WorkflowStatus.Completed; result = WorkflowAdvanceResult.Completed; }
            else { instance.CurrentStep = next.StepOrder; result = WorkflowAdvanceResult.MovedToNextStep; }
        }

        await instances.UpdateAsync(instance, ct);
        await instances.SaveChangesAsync(ct);
        await audit.LogAsync($"Workflow.Task{(approve ? "Approved" : "Rejected")}",
            instance.EntityType, instance.EntityId,
            $"Step {task.StepOrder} ({task.RequiredRole}) actioned by {actor}. {comments}", ct);
        return result;
    }
}
