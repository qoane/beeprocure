using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Workflow;

public class WorkflowTask : BaseEntity
{
    public Guid WorkflowInstanceId { get; set; }
    public int StepOrder { get; set; }
    public string RequiredRole { get; set; } = default!;
    public string RuleName { get; set; } = "";            // which rule injected this step
    public DateTimeOffset DueAt { get; set; }
    public string? EscalationRole { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Pending;
    public string? ActionedBy { get; set; }
    public DateTimeOffset? ActionedAt { get; set; }
    public string? Comments { get; set; }
}

public enum TaskStatus { Pending, Approved, Rejected, Escalated }
