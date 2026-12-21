using System.Reflection;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>
/// Shared EF Core behaviour for every module context: apply the module's configurations, enforce the
/// ChurchId boundary with a global query filter (Blueprint sections 2 and 9.5), and stamp audit
/// fields and the tenant key on save (Blueprint section 5.2).
/// </summary>
/// <remarks>
/// One context per module keeps each schema and its migration chain owned by one module. Cross-module
/// references are by identifier only, so there are no cross-schema foreign keys (Blueprint
/// section 10.1).
/// </remarks>
public abstract class AppDbContextBase : DbContext
{
    private readonly IClock _clock;
    private readonly UnitOfWork _unitOfWork;
    private readonly Guid? _userId;
    private readonly string _configurationNamespace;

    protected AppDbContextBase(
        DbContextOptions options,
        ICurrentUser currentUser,
        IClock clock,
        UnitOfWork unitOfWork,
        string configurationNamespace)
        : base(options)
    {
        _clock = clock;
        _unitOfWork = unitOfWork;
        _userId = currentUser.UserId;
        _configurationNamespace = configurationNamespace;

        // Captured once per request-scoped context; referenced by the global query filter below.
        ChurchIdFilter = currentUser.ChurchId ?? Guid.Empty;

        // Join the request's transaction at construction, so that reads as well as writes run inside
        // it (PostgreSQL rejects a command that is not enlisted in the connection's transaction).
        EnlistInUnitOfWork();
    }

    /// <summary>
    /// The church boundary of the active request. Referenced directly by the global query filter so
    /// that EF Core re-evaluates it per query rather than baking a value into the cached model.
    /// </summary>
    protected Guid ChurchIdFilter { get; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            Assembly.GetExecutingAssembly(),
            type => type.Namespace is not null
                    && type.Namespace.StartsWith(_configurationNamespace, StringComparison.Ordinal));

        ApplyTenantQueryFilters(modelBuilder);
    }

    /// <summary>
    /// Applies a ChurchId filter to every tenant-scoped entity in this context. A request with no
    /// resolved church therefore sees nothing rather than everything.
    /// </summary>
    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        var applyFilter = typeof(AppDbContextBase)
            .GetMethod(nameof(ApplyFilterFor), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            applyFilter.MakeGenericMethod(entityType.ClrType).Invoke(this, new object[] { modelBuilder });
        }
    }

    private void ApplyFilterFor<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScoped
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(entity => entity.ChurchId == ChurchIdFilter);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyStamps();
        EnlistInUnitOfWork();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Joins this context to the request's ambient transaction, so its writes and the audit context's
    /// writes commit as one unit (Blueprint section 9.5). Outside a request-scoped transaction — for
    /// example during start-up seeding — the context keeps EF Core's own per-save transaction.
    /// </summary>
    private void EnlistInUnitOfWork()
    {
        if (_unitOfWork.Transaction is { } transaction && Database.CurrentTransaction is null)
        {
            Database.UseTransaction(transaction);
        }
    }

    private void ApplyStamps()
    {
        var now = _clock.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            EnforceIdentity(entry);
            EnforceTenantBoundary(entry);

            if (entry.Entity is not IAuditableEntity auditable)
            {
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    auditable.CreatedAtUtc = now;
                    auditable.CreatedByUserId = _userId;
                    break;

                case EntityState.Modified:
                    auditable.ModifiedAtUtc = now;
                    auditable.ModifiedByUserId = _userId;
                    break;
            }
        }
    }

    /// <summary>
    /// Refuses to persist an entity whose identifier has been cleared. The id is generated when the
    /// entity is created (Blueprint section 9.5), so an empty one means the row would have no identity.
    /// </summary>
    private static void EnforceIdentity(EntityEntry entry)
    {
        if (entry.State == EntityState.Added
            && entry.Entity is Entity entity
            && entity.Id == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"{entity.GetType().Name} has an empty Id; identifiers are generated on creation and cannot be Guid.Empty.");
        }
    }

    /// <summary>
    /// Keeps every write inside the request's church boundary (Blueprint sections 2 and 9.5). A new
    /// tenant row inherits the request's church; a tenant row can never be saved without a church,
    /// nor under a church other than the request's. This is the central counterpart to the read-side
    /// query filter — without it, a write could create or move data across the tenant boundary.
    /// During trusted start-up seeding there is no request church, so only the "must have a church"
    /// rule applies and the seeder supplies the id explicitly.
    /// </summary>
    private void EnforceTenantBoundary(EntityEntry entry)
    {
        if (entry.Entity is not ITenantScoped tenantScoped
            || entry.State is not (EntityState.Added or EntityState.Modified))
        {
            return;
        }

        if (entry.State == EntityState.Added && tenantScoped.ChurchId == Guid.Empty)
        {
            tenantScoped.ChurchId = ChurchIdFilter;
        }

        if (tenantScoped.ChurchId == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"{entry.Entity.GetType().Name} is tenant-scoped but has no ChurchId; a tenant row can only be saved within a resolved church boundary.");
        }

        if (ChurchIdFilter != Guid.Empty && tenantScoped.ChurchId != ChurchIdFilter)
        {
            throw new InvalidOperationException(
                $"{entry.Entity.GetType().Name} belongs to church {tenantScoped.ChurchId} but the request "
                + $"is scoped to church {ChurchIdFilter}; cross-church writes are not allowed.");
        }
    }
}
