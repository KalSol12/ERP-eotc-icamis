namespace EotcIcamis.Core.Primitives;

/// <summary>
/// Base type for every persisted aggregate.
/// Identifiers are GUID v7 so that values are generated in the application, sort close to
/// insertion order for index locality, and stay cheap when used in composite keys together
/// with ChurchId (Blueprint section 9.5).
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// The entity's identifier, generated once on construction. It is immutable afterwards: a
    /// persisted aggregate is always identified by the same value, so nothing outside the entity
    /// (and the persistence layer materialising an existing row) can change it. EF Core assigns it
    /// through the private setter when it reads a row back.
    /// </summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();
}

/// <summary>
/// Audit stamp carried by every mutable entity (Blueprint section 5.2: audit user creation and
/// changes, including actor, timestamp and old/new values).
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAtUtc { get; set; }

    Guid? CreatedByUserId { get; set; }

    DateTimeOffset? ModifiedAtUtc { get; set; }

    Guid? ModifiedByUserId { get; set; }
}

/// <summary>
/// Marks an entity as belonging to exactly one church. Every tenant-scoped table carries
/// ChurchId, and unique constraints are composite with it (Blueprint sections 2 and 9.5).
/// </summary>
public interface ITenantScoped
{
    Guid ChurchId { get; set; }
}

/// <summary>
/// Common base for tenant-scoped, audited entities. This is the shape used by almost every
/// entity in Phase 1.
/// </summary>
public abstract class TenantEntity : Entity, ITenantScoped, IAuditableEntity
{
    public Guid ChurchId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTimeOffset? ModifiedAtUtc { get; set; }

    public Guid? ModifiedByUserId { get; set; }
}
