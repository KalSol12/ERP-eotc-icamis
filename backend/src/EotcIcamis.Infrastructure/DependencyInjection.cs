using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.DataMigration;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Infrastructure.Security;
using EotcIcamis.Infrastructure.Seeding;
using EotcIcamis.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EotcIcamis.Infrastructure;

/// <summary>
/// Registers the infrastructure services and the module contexts. One context per module keeps
/// each schema and its migration chain owned by a single module (Blueprint section 10.1).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IPermissionCacheVersion, InMemoryPermissionCacheVersion>();
        services.AddSingleton<IEthiopianCalendar, EthiopianCalendar>();
        services.AddMemoryCache();

        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddScoped<IOrganizationDirectory, OrganizationDirectory>();
        services.AddScoped<IPersonDirectory, PersonDirectory>();
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<INumberSequenceService, NumberSequenceService>();
        services.AddScoped<IApproverDirectory, ApproverDirectory>();
        services.AddScoped<IWorkflowEngine, WorkflowEngine>();

        // Modules that raise workflows hand their subject to the engine through these: the engine
        // completes an instance, the dispatcher finds the handler that owns the subject type.
        services.AddScoped<IWorkflowSubjectDispatcher, WorkflowSubjectDispatcher>();
        services.AddScoped<IWorkflowSubjectHandler, ParishMembershipWorkflowHandler>();

        services.AddScoped<IPermissionResolver, PermissionResolver>();
        services.AddScoped<AuthService>();
        services.AddScoped<PlatformSeeder>();
        services.AddScoped<WorkflowApplicationService>();
        services.AddScoped<ILocalizationService, LocalizationService>();

        // One connection and one transaction per request, shared by every module context so that a
        // business change and its audit entry commit together (Blueprint section 9.5).
        services.AddScoped<UnitOfWork>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<UnitOfWork>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<JwtTokenService>();

        services.Configure<LegacyDatabaseOptions>(configuration.GetSection(LegacyDatabaseOptions.SectionName));

        services.AddDbContext<OrganizationDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(OrganizationDbContext).Assembly.FullName)));

        services.AddDbContext<IdentityDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName)));

        services.AddDbContext<AuditDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(AuditDbContext).Assembly.FullName)));

        services.AddDbContext<PlatformDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName)));

        services.AddDbContext<WorkflowDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(WorkflowDbContext).Assembly.FullName)));

        services.AddDbContext<GovernanceDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(GovernanceDbContext).Assembly.FullName)));

        services.AddDbContext<WorkforceDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(WorkforceDbContext).Assembly.FullName)));

        services.AddDbContext<ParishRegistryDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(ParishRegistryDbContext).Assembly.FullName)));

        services.AddDbContext<FinanceDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<UnitOfWork>().Connection,
            npgsql => npgsql.MigrationsAssembly(typeof(FinanceDbContext).Assembly.FullName)));

        return services;
    }
}
