using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Tenders;

/// <summary>
/// A sealed electronic bid. The payload is AES-encrypted at rest and cannot
/// be read by any user or administrator until the controlled bid-opening
/// process runs after the tender closing time.
/// </summary>
public class Bid : BaseEntity
{
    public Guid TenderId { get; set; }
    public Guid SupplierId { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public byte[] SealedPayload { get; set; } = [];
    public byte[] Iv { get; set; } = [];
    public bool IsOpened { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    /// <summary>Populated only after the controlled bid opening.</summary>
    public decimal? DisclosedAmount { get; set; }
}
