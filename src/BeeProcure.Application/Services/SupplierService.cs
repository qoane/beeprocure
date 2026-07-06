using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Engines;
using BeeProcure.Application.Exceptions;
using BeeProcure.Domain.Suppliers;

namespace BeeProcure.Application.Services;

public class SupplierService(
    IRepository<Supplier> suppliers,
    NotificationService notifications,
    IAuditService audit,
    ICurrentUser user)
{
    public async Task<Supplier> RegisterAsync(RegisterSupplierDto dto, CancellationToken ct = default)
    {
        // Business rule: duplicate detection on unique identifiers.
        var dupes = await suppliers.ListAsync(s =>
            s.TaxNumber == dto.TaxNumber || s.RegistrationNumber == dto.RegistrationNumber, ct);
        if (dupes.Count > 0)
            throw new DomainRuleException(
                $"A supplier with the same tax or registration number already exists ({dupes[0].CompanyName}).");

        var supplier = new Supplier
        {
            CompanyName = dto.CompanyName,
            RegistrationNumber = dto.RegistrationNumber,
            TaxNumber = dto.TaxNumber,
            ContactEmail = dto.ContactEmail,
            ContactPhone = dto.ContactPhone,
            ProfileJson = dto.ProfileJson ?? "{}",
            CreatedBy = dto.ContactEmail
        };
        await suppliers.AddAsync(supplier, ct);
        await suppliers.SaveChangesAsync(ct);
        await audit.LogAsync("Supplier.Registered", nameof(Supplier), supplier.Id, supplier.CompanyName, ct);

        await notifications.SendAsync("SupplierRegistered", supplier.ContactEmail, supplier.ContactPhone,
            new Dictionary<string, string> { ["CompanyName"] = supplier.CompanyName }, ct);
        return supplier;
    }

    public async Task<Supplier> VerifyAsync(Guid id, bool approve, CancellationToken ct = default)
    {
        var supplier = await suppliers.GetAsync(id, ct) ?? throw new DomainRuleException("Supplier not found.");
        supplier.Status = approve ? SupplierStatus.Active : SupplierStatus.Rejected;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = user.UserName;
        await suppliers.UpdateAsync(supplier, ct);
        await suppliers.SaveChangesAsync(ct);
        await audit.LogAsync($"Supplier.{(approve ? "Verified" : "Rejected")}", nameof(Supplier), id, supplier.CompanyName, ct);

        await notifications.SendAsync(approve ? "SupplierApproved" : "SupplierRejected",
            supplier.ContactEmail, supplier.ContactPhone,
            new Dictionary<string, string> { ["CompanyName"] = supplier.CompanyName }, ct);
        return supplier;
    }
}
