using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Organization.Domain;

/// <summary>
/// The tenant root (Blueprint section 9.1). Every tenant-scoped table carries ChurchId and every
/// unique constraint is composite with it, so this entity deliberately does not implement
/// <see cref="ITenantScoped"/> — it is the tenant.
/// </summary>
public class Church : Entity, IAuditableEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Amharic name. Stored in full UTF-8 (Blueprint section 8.2).</summary>
    public string? NameAm { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTimeOffset? ModifiedAtUtc { get; set; }

    public Guid? ModifiedByUserId { get; set; }
}
