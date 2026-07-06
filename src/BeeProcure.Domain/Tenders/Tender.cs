using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Tenders;

public class Tender : BaseEntity
{
    public string Reference { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Description { get; set; } = "";
    public ProcurementMethod Method { get; set; } = ProcurementMethod.Rfq;
    public TenderStatus Status { get; set; } = TenderStatus.Draft;
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset ClosesAt { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    public string? OpenedBy { get; set; }
}

public enum ProcurementMethod { Rfi, Rfq, Rfp, OpenTender, RestrictedTender }
public enum TenderStatus { Draft, Published, Closed, BidsOpened, Awarded, Cancelled }
