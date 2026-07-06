using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Engines;
using BeeProcure.Application.Exceptions;
using BeeProcure.Domain.Suppliers;
using BeeProcure.Domain.Tenders;

namespace BeeProcure.Application.Services;

public interface IBidSealingKeyProvider { byte[] Key { get; } }

public class TenderService(
    IRepository<Tender> tenders,
    IRepository<Bid> bids,
    IRepository<Supplier> suppliers,
    NotificationService notifications,
    IAuditService audit,
    ICurrentUser user,
    IBidSealingKeyProvider sealing)
{
    public async Task<Tender> CreateAsync(CreateTenderDto dto, CancellationToken ct = default)
    {
        var all = await tenders.ListAsync(ct: ct);
        var tender = new Tender
        {
            Reference = $"LCA-TDR-{DateTime.UtcNow:yyyy}-{all.Count + 1:D3}",
            Title = dto.Title,
            Description = dto.Description,
            Method = Enum.Parse<ProcurementMethod>(dto.Method, ignoreCase: true),
            ClosesAt = dto.ClosesAt,
            CreatedBy = user.UserName
        };
        await tenders.AddAsync(tender, ct);
        await tenders.SaveChangesAsync(ct);
        await audit.LogAsync("Tender.Created", nameof(Tender), tender.Id, tender.Reference, ct);
        return tender;
    }

    public async Task<Tender> PublishAsync(Guid id, CancellationToken ct = default)
    {
        var tender = await tenders.GetAsync(id, ct) ?? throw new DomainRuleException("Tender not found.");
        if (tender.Status != TenderStatus.Draft) throw new DomainRuleException("Only draft tenders can be published.");
        if (tender.ClosesAt <= DateTimeOffset.UtcNow) throw new DomainRuleException("Closing time must be in the future.");

        tender.Status = TenderStatus.Published;
        tender.PublishedAt = DateTimeOffset.UtcNow;
        await tenders.UpdateAsync(tender, ct);
        await tenders.SaveChangesAsync(ct);
        await audit.LogAsync("Tender.Published", nameof(Tender), id, tender.Reference, ct);

        // Notify every active supplier by email AND sms - the demo moment.
        var active = await suppliers.ListAsync(s => s.Status == SupplierStatus.Active, ct);
        foreach (var s in active)
        {
            await notifications.SendAsync("TenderPublished", s.ContactEmail, s.ContactPhone,
                new Dictionary<string, string>
                {
                    ["CompanyName"] = s.CompanyName, ["Reference"] = tender.Reference,
                    ["Title"] = tender.Title, ["ClosesAt"] = tender.ClosesAt.ToString("dd MMM yyyy HH:mm 'UTC'")
                }, ct);
        }
        return tender;
    }

    public async Task<object> SubmitBidAsync(Guid tenderId, SubmitBidDto dto, CancellationToken ct = default)
    {
        var tender = await tenders.GetAsync(tenderId, ct) ?? throw new DomainRuleException("Tender not found.");
        if (tender.Status != TenderStatus.Published) throw new DomainRuleException("Tender is not open for bids.");
        if (DateTimeOffset.UtcNow > tender.ClosesAt)
            throw new DomainRuleException("The submission deadline has passed. Late bids are not accepted.");

        var supplier = await suppliers.GetAsync(dto.SupplierId, ct) ?? throw new DomainRuleException("Supplier not found.");
        if (supplier.Status != SupplierStatus.Active) throw new DomainRuleException("Only verified suppliers may bid.");

        var existing = await bids.ListAsync(b => b.TenderId == tenderId && b.SupplierId == dto.SupplierId, ct);
        if (existing.Count > 0) throw new DomainRuleException("This supplier has already submitted a bid for this tender.");

        // Seal: AES-256-CBC encrypt the bid content at rest.
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { dto.Amount, dto.TechnicalResponse });
        using var aes = Aes.Create();
        aes.Key = sealing.Key;
        aes.GenerateIV();
        var sealed_ = aes.EncryptCbc(payload, aes.IV);

        var bid = new Bid
        {
            TenderId = tenderId, SupplierId = dto.SupplierId,
            SubmittedAt = DateTimeOffset.UtcNow, SealedPayload = sealed_, Iv = aes.IV,
            CreatedBy = supplier.ContactEmail
        };
        await bids.AddAsync(bid, ct);
        await bids.SaveChangesAsync(ct);
        await audit.LogAsync("Bid.SubmittedSealed", nameof(Bid), bid.Id,
            $"Tender {tender.Reference}; supplier {supplier.CompanyName}. Content sealed.", ct);

        await notifications.SendAsync("BidReceived", supplier.ContactEmail, supplier.ContactPhone,
            new Dictionary<string, string>
            {
                ["CompanyName"] = supplier.CompanyName, ["Reference"] = tender.Reference,
                ["SubmittedAt"] = bid.SubmittedAt.ToString("dd MMM yyyy HH:mm:ss 'UTC'")
            }, ct);

        return new { BidId = bid.Id, tender.Reference, bid.SubmittedAt, Status = "Sealed" };
    }

    /// <summary>Any attempt to view bid content before the controlled opening is blocked and audited.</summary>
    public async Task<object> PeekBidsAsync(Guid tenderId, CancellationToken ct = default)
    {
        var tender = await tenders.GetAsync(tenderId, ct) ?? throw new DomainRuleException("Tender not found.");
        var tenderBids = await bids.ListAsync(b => b.TenderId == tenderId, ct);

        if (tender.OpenedAt is null)
        {
            await audit.LogAsync("Bid.OpenAttemptBlocked", nameof(Tender), tenderId,
                $"{user.UserName} ({user.Role}) attempted to view sealed bids for {tender.Reference} " +
                $"before bid opening. Access denied and recorded.", ct);
            throw new SealedBidException(
                $"Bids for {tender.Reference} are sealed until the controlled bid opening after " +
                $"{tender.ClosesAt:dd MMM yyyy HH:mm 'UTC'}. This attempt has been recorded in the audit trail.");
        }

        return await MaterializeOpenedBids(tenderBids, ct);
    }

    public async Task<object> OpenBidsAsync(Guid tenderId, CancellationToken ct = default)
    {
        var tender = await tenders.GetAsync(tenderId, ct) ?? throw new DomainRuleException("Tender not found.");
        if (tender.OpenedAt is not null) throw new DomainRuleException("Bids have already been opened.");
        if (DateTimeOffset.UtcNow < tender.ClosesAt)
        {
            await audit.LogAsync("Bid.EarlyOpeningBlocked", nameof(Tender), tenderId,
                $"{user.UserName} ({user.Role}) attempted bid opening before the closing time.", ct);
            throw new SealedBidException(
                $"Bid opening cannot begin before the closing time ({tender.ClosesAt:dd MMM yyyy HH:mm 'UTC'}).");
        }
        if (!string.Equals(user.Role, "ProcurementManager", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(user.Role, "CFO", StringComparison.OrdinalIgnoreCase))
            throw new DomainRuleException("Only an authorized official may perform the bid opening.");

        var tenderBids = await bids.ListAsync(b => b.TenderId == tenderId, ct);
        foreach (var bid in tenderBids)
        {
            using var aes = Aes.Create();
            aes.Key = sealing.Key;
            var plain = aes.DecryptCbc(bid.SealedPayload, bid.Iv);
            var doc = JsonDocument.Parse(plain);
            bid.IsOpened = true;
            bid.OpenedAt = DateTimeOffset.UtcNow;
            bid.DisclosedAmount = doc.RootElement.GetProperty("Amount").GetDecimal();
            await bids.UpdateAsync(bid, ct);
        }

        tender.Status = TenderStatus.BidsOpened;
        tender.OpenedAt = DateTimeOffset.UtcNow;
        tender.OpenedBy = user.UserName;
        await tenders.UpdateAsync(tender, ct);
        await tenders.SaveChangesAsync(ct);
        await audit.LogAsync("Bid.OpeningCompleted", nameof(Tender), tenderId,
            $"Controlled bid opening by {user.UserName} ({user.Role}); {tenderBids.Count} bid(s) unsealed.", ct);

        return await MaterializeOpenedBids(tenderBids, ct);
    }

    private async Task<object> MaterializeOpenedBids(List<Bid> tenderBids, CancellationToken ct)
    {
        var result = new List<object>();
        foreach (var b in tenderBids)
        {
            var s = await suppliers.GetAsync(b.SupplierId, ct);
            string? technical = null;
            if (b.IsOpened)
            {
                using var aes = Aes.Create();
                aes.Key = sealing.Key;
                var plain = aes.DecryptCbc(b.SealedPayload, b.Iv);
                technical = JsonDocument.Parse(plain).RootElement
                    .TryGetProperty("TechnicalResponse", out var t) ? t.GetString() : null;
            }
            result.Add(new
            {
                BidId = b.Id, Supplier = s?.CompanyName ?? "?", b.SubmittedAt,
                b.IsOpened, b.OpenedAt, Amount = b.DisclosedAmount, TechnicalResponse = technical
            });
        }
        return result;
    }
}
