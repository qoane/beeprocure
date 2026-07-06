using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Configuration;

/// <summary>
/// A Shesha-style form configuration. The UI renders whatever is in
/// <see cref="Markup"/> (JSON component tree), so adding a field to a
/// screen is a data change, not a deployment.
/// </summary>
public class FormDefinition : BaseEntity
{
    public string Name { get; set; } = default!;        // e.g. "supplier-registration"
    public string Module { get; set; } = default!;      // e.g. "Suppliers"
    public string Markup { get; set; } = "{}";           // JSON component tree
    public int Version { get; set; } = 1;
    public bool IsPublished { get; set; } = true;
}
