using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Configuration;

/// <summary>
/// A configurable business rule that injects an approval step into a
/// workflow when its condition matches. Changing a threshold in the admin
/// screen immediately changes how the next transaction routes.
/// </summary>
public class ApprovalRule : BaseEntity
{
    public string Name { get; set; } = default!;
    public string EntityType { get; set; } = default!;   // "Requisition", "Tender", ...
    public string Field { get; set; } = "TotalAmount";
    public RuleOperator Operator { get; set; } = RuleOperator.GreaterThanOrEqual;
    public decimal Value { get; set; }
    public string RequiredRole { get; set; } = default!; // role that must action the step
    public int StepOrder { get; set; }                    // position in the chain
    public int EscalationHours { get; set; } = 48;        // SLA before escalation
    public string? EscalationRole { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum RuleOperator { GreaterThan, GreaterThanOrEqual, LessThan, LessThanOrEqual, Equal }
