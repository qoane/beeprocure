using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Auditing;

public class AuditLog : BaseEntity
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Actor { get; set; } = default!;
    public string ActorRole { get; set; } = "";
    public string Action { get; set; } = default!;        // e.g. "Bid.OpenAttemptBlocked"
    public string EntityType { get; set; } = default!;
    public Guid? EntityId { get; set; }
    public string Details { get; set; } = "";
}
