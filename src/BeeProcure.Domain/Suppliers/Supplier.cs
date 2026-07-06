using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Suppliers;

public class Supplier : BaseEntity
{
    public string CompanyName { get; set; } = default!;
    public string RegistrationNumber { get; set; } = default!;
    public string TaxNumber { get; set; } = default!;
    public string ContactEmail { get; set; } = default!;
    public string ContactPhone { get; set; } = default!;
    public SupplierStatus Status { get; set; } = SupplierStatus.PendingVerification;
    /// <summary>Values captured by the dynamic registration form beyond the core fields.</summary>
    public string ProfileJson { get; set; } = "{}";
}

public enum SupplierStatus { PendingVerification, Active, Rejected, Suspended, Blacklisted }
