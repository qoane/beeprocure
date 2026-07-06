using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Engines;
using BeeProcure.Application.Exceptions;
using BeeProcure.Domain.Requisitions;
using BeeProcure.Domain.Workflow;

namespace BeeProcure.Application.Services;

public class RequisitionService(
    IRepository<Requisition> requisitions,
    IRepository<WorkflowInstance> instances,
    IRepository<WorkflowTask> tasks,
    RuleEngine rules,
    WorkflowEngine workflow,
    NotificationService notifications,
    IAuditService audit,
    ICurrentUser user)
{
    public async Task<Requisition> CreateAsync(CreateRequisitionDto dto, CancellationToken ct = default)
    {
        var all = await requisitions.ListAsync(ct: ct);
        var req = new Requisition
        {
            Reference = $"REQ-{DateTime.UtcNow:yyyy}-{all.Count + 1:D4}",
            Title = dto.Title,
            Department = dto.Department,
            RequestedBy = user.UserName,
            Justification = dto.Justification,
            TotalAmount = dto.TotalAmount,
            BudgetLine = dto.BudgetLine,
            DataJson = dto.DataJson ?? "{}",
            CreatedBy = user.UserName
        };
        await requisitions.AddAsync(req, ct);
        await requisitions.SaveChangesAsync(ct);
        await audit.LogAsync("Requisition.Created", nameof(Requisition), req.Id, req.Reference, ct);
        return req;
    }

    public async Task<object> SubmitAsync(Guid id, CancellationToken ct = default)
    {
        var req = await requisitions.GetAsync(id, ct) ?? throw new DomainRuleException("Requisition not found.");
        if (req.Status != RequisitionStatus.Draft)
            throw new DomainRuleException("Only draft requisitions can be submitted.");

        // The configurable part: the rule engine decides the approval chain
        // from whatever thresholds are configured *right now*.
        var chain = await rules.BuildApprovalChainAsync(nameof(Requisition), req.TotalAmount, ct);

        if (chain.Count == 0)
        {
            req.Status = RequisitionStatus.Approved;
            await requisitions.UpdateAsync(req, ct);
            await requisitions.SaveChangesAsync(ct);
            await audit.LogAsync("Requisition.AutoApproved", nameof(Requisition), req.Id,
                "No approval rule matched - auto-approved per policy.", ct);
            return new { req.Reference, Status = req.Status.ToString(), ApprovalChain = Array.Empty<string>() };
        }

        req.Status = RequisitionStatus.PendingApproval;
        await requisitions.UpdateAsync(req, ct);
        var instance = await workflow.StartAsync(nameof(Requisition), req.Id, chain, ct);

        await notifications.SendAsync("TaskAssigned", null, null, new Dictionary<string, string>
        {
            ["Role"] = chain[0].Role, ["Reference"] = req.Reference,
            ["Title"] = req.Title, ["Amount"] = req.TotalAmount.ToString("N2")
        }, ct);

        return new
        {
            req.Reference,
            Status = req.Status.ToString(),
            WorkflowInstanceId = instance.Id,
            ApprovalChain = chain.Select(s => $"{s.Order}. {s.Role} (rule: {s.RuleName})").ToArray()
        };
    }

    public async Task<object> ActionAsync(Guid requisitionId, Guid taskId, bool approve, string? comments, CancellationToken ct = default)
    {
        var req = await requisitions.GetAsync(requisitionId, ct) ?? throw new DomainRuleException("Requisition not found.");
        var result = await workflow.ActionTaskAsync(taskId, approve, user.UserName, user.Role, comments, ct);

        if (result == WorkflowAdvanceResult.Completed) req.Status = RequisitionStatus.Approved;
        if (result == WorkflowAdvanceResult.Rejected) req.Status = RequisitionStatus.Rejected;
        await requisitions.UpdateAsync(req, ct);
        await requisitions.SaveChangesAsync(ct);

        if (result != WorkflowAdvanceResult.MovedToNextStep)
        {
            await notifications.SendAsync(
                result == WorkflowAdvanceResult.Completed ? "RequisitionApproved" : "RequisitionRejected",
                null, null,
                new Dictionary<string, string> { ["Reference"] = req.Reference, ["Title"] = req.Title }, ct);
        }
        return new { req.Reference, Status = req.Status.ToString(), Workflow = result.ToString() };
    }

    public async Task<List<object>> PendingTasksForRoleAsync(string role, CancellationToken ct = default)
    {
        var pending = await tasks.ListAsync(t =>
            t.Status == BeeProcure.Domain.Workflow.TaskStatus.Pending &&
            t.RequiredRole.ToLower() == role.ToLower(), ct);

        var result = new List<object>();
        foreach (var t in pending)
        {
            var instance = await instances.GetAsync(t.WorkflowInstanceId, ct);
            if (instance is null || instance.Status != WorkflowStatus.Running || instance.CurrentStep != t.StepOrder) continue;
            var req = await requisitions.GetAsync(instance.EntityId, ct);
            if (req is null) continue;
            result.Add(new
            {
                TaskId = t.Id, RequisitionId = req.Id, req.Reference, req.Title,
                req.TotalAmount, req.Department, t.StepOrder, t.RuleName, t.DueAt
            });
        }
        return result;
    }
}
