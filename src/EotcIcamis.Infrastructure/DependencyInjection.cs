using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Infrastructure.Security;
using EotcIcamis.Infrastructure.Seeding;
using EotcIcamis.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EotcIcamis.Infrastructure;

/// <summary>
/// Registers the infrastructure services and the four module contexts. One context per module keeps
/// each schema and its migration chain owned by a single module (Blueprint section 10.1).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddHttpContextAccessor();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IPermissionCacheVersion, InMemoryPermissionCacheVersion>();
        services.AddMemoryCache();

        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddScoped<IOrganizationDirectory, OrganizationDirectory>();
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<INumberSequenceService, NumberSequenceService>();
        services.AddScoped<IPermissionResolver, PermissionResolver>();
        services.AddScoped<AuthService>();
        services.AddScoped<PlatformSeeder>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<JwtTokenService>();

        services.AddDbContext<OrganizationDbContext>(options => options.UseNpgsql(
            connectionString, npgsql => npgsql.MigrationsAssembly(typeof(OrganizationDbContext).Assembly.FullName)));

        services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(
            connectionString, npgsql => npgsql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName)));

        services.AddDbContext<AuditDbContext>(options => options.UseNpgsql(
            connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AuditDbContext).Assembly.FullName)));

        services.AddDbContext<PlatformDbContext>(options => options.UseNpgsql(
            connectionString, npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName)));

        return services;
    }
}
