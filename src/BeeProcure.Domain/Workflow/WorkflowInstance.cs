using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Workflow;

public class WorkflowInstance : BaseEntity
{
    public string EntityType { get; set; } = default!;
    public Guid EntityId { get; set; }
    public WorkflowStatus Status { get; set; } = WorkflowStatus.Running;
    public int CurrentStep { get; set; } = 1;
}

public enum WorkflowStatus { Running, Completed, Rejected }
