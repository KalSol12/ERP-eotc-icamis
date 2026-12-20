using System.Reflection;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using Microsoft.EntityFrameworkCore;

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
public abstract class AppDbContextBase : DbContext, IUnitOfWork
{
    private readonly IClock _clock;
    private readonly Guid? _userId;
    private readonly string _configurationNamespace;

    protected AppDbContextBase(
        DbContextOptions options,
        ICurrentUser currentUser,
        IClock clock,
        string configurationNamespace)
        : base(options)
    {
        _clock = clock;
        _userId = currentUser.UserId;
        _configurationNamespace = configurationNamespace;

        // Captured once per request-scoped context; referenced by the global query filter below.
        ChurchIdFilter = currentUser.ChurchId ?? Guid.Empty;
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
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyStamps()
    {
        var now = _clock.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is ITenantScoped tenantScoped
                && entry.State == EntityState.Added
                && tenantScoped.ChurchId == Guid.Empty)
            {
                tenantScoped.ChurchId = ChurchIdFilter;
            }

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
}
