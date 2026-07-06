using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Configuration;

namespace BeeProcure.Application.Engines;

public record ApprovalStep(int Order, string Role, string RuleName, int EscalationHours, string? EscalationRole);

/// <summary>
/// Evaluates the configured <see cref="ApprovalRule"/> set against a
/// transaction and produces the approval chain. Because rules live in the
/// database, changing a threshold in the admin screen changes routing for
/// the very next transaction - no redeploy.
/// </summary>
public class RuleEngine(IRepository<ApprovalRule> rules)
{
    public async Task<List<ApprovalStep>> BuildApprovalChainAsync(
        string entityType, decimal amount, CancellationToken ct = default)
    {
        var active = await rules.ListAsync(r => r.IsActive && r.EntityType == entityType, ct);

        var matched = active
            .Where(r => Matches(r, amount))
            .OrderBy(r => r.StepOrder)
            .Select(r => new ApprovalStep(r.StepOrder, r.RequiredRole, r.Name, r.EscalationHours, r.EscalationRole))
            .GroupBy(s => s.Role)                 // never ask the same role twice
            .Select(g => g.First())
            .OrderBy(s => s.Order)
            .ToList();

        // Re-number sequentially so the workflow engine can advance step by step.
        return matched.Select((s, i) => s with { Order = i + 1 }).ToList();
    }

    private static bool Matches(ApprovalRule r, decimal amount) => r.Operator switch
    {
        RuleOperator.GreaterThan        => amount >  r.Value,
        RuleOperator.GreaterThanOrEqual => amount >= r.Value,
        RuleOperator.LessThan           => amount <  r.Value,
        RuleOperator.LessThanOrEqual    => amount <= r.Value,
        RuleOperator.Equal              => amount == r.Value,
        _ => false
    };
}
