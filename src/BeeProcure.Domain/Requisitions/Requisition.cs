using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Requisitions;

public class Requisition : BaseEntity
{
    public string Reference { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Department { get; set; } = default!;
    public string RequestedBy { get; set; } = default!;
    public string Justification { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string BudgetLine { get; set; } = "";
    public RequisitionStatus Status { get; set; } = RequisitionStatus.Draft;
    /// <summary>Values captured by the dynamic requisition form beyond the core fields.</summary>
    public string DataJson { get; set; } = "{}";
}

public enum RequisitionStatus { Draft, PendingApproval, Approved, Rejected }
