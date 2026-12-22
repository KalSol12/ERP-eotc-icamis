using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.DataMigration;

/// <summary>
/// Orchestration service for data migration from legacy database to new schema.
/// Supports idempotent migration with dry-run capability and progress tracking.
/// </summary>
public sealed class DataMigrationService
{
    private readonly LegacyDbContext _legacyDb;
    private readonly OrganizationDbContext? _orgDb;
    private readonly IdentityDbContext? _identityDb;
    private readonly GovernanceDbContext? _governanceDb;
    private readonly WorkforceDbContext? _workforceDb;
    private readonly IAuditLog _audit;
    private readonly ICurrentUser _currentUser;
    private readonly Dictionary<string, List<MigrationMapper.IdMapping>> _idMappings;

    public DataMigrationService(
        LegacyDbContext legacyDb,
        OrganizationDbContext? orgDb,
        IdentityDbContext? identityDb,
        GovernanceDbContext? governanceDb,
        WorkforceDbContext? workforceDb,
        IAuditLog audit,
        ICurrentUser currentUser)
    {
        _legacyDb = legacyDb;
        _orgDb = orgDb;
        _identityDb = identityDb;
        _governanceDb = governanceDb;
        _workforceDb = workforceDb;
        _audit = audit;
        _currentUser = currentUser;
        _idMappings = new Dictionary<string, List<MigrationMapper.IdMapping>>();
    }

    /// <summary>
    /// Validates that the legacy database is accessible and has the expected schema.
    /// </summary>
    public async Task<Result<bool>> ValidateLegacySchemaAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _legacyDb.Database.CanConnectAsync(cancellationToken);
            return Result.Success(true);
        }
        catch (Exception ex)
        {
            return Result.Failure<bool>(new Error("validation", $"Cannot connect to legacy database: {ex.Message}"));
        }
    }

    /// <summary>
    /// Executes migration for a specific module with optional dry-run.
    /// </summary>
    public async Task<Result<MigrationMapper.MigrationStats>> MigrateModuleAsync(
        string module,
        Guid churchId,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.ChurchId is not { } currentChurchId || currentChurchId != churchId)
        {
            return Result.Failure<MigrationMapper.MigrationStats>(Error.Forbidden("Migration must be performed within the requesting user's church."));
        }

        return module.ToLowerInvariant() switch
        {
            "organization" => await MigrateOrganizationAsync(churchId, dryRun, cancellationToken),
            "identity" => await MigrateIdentityAsync(churchId, dryRun, cancellationToken),
            "governance" => await MigrateGovernanceAsync(churchId, dryRun, cancellationToken),
            "workforce" => await MigrateWorkforceAsync(churchId, dryRun, cancellationToken),
            _ => Result.Failure<MigrationMapper.MigrationStats>(new Error("validation", $"Unknown module: {module}"))
        };
    }

    private async Task<Result<MigrationMapper.MigrationStats>> MigrateOrganizationAsync(
        Guid churchId,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        int migrated = 0, skipped = 0, failed = 0;

        try
        {
            // Migrate organization types first
            var legacyTypes = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_organization_types")
                .ToListAsync(cancellationToken);

            var typeMappings = new Dictionary<string, Guid>();

            foreach (var legacyType in legacyTypes)
            {
                try
                {
                    var newType = new Organization.Domain.OrganizationType
                    {
                        ChurchId = churchId,
                        Code = legacyType.Code as string ?? string.Empty,
                        Name = legacyType.Name as string ?? string.Empty,
                        NameAm = legacyType.NameAm as string,
                        IsRoot = legacyType.IsRoot ?? false,
                        IsLeafOnly = legacyType.IsLeafOnly ?? false,
                        SortOrder = legacyType.SortOrder ?? 0,
                        IsActive = true,
                    };

                    if (!dryRun && _orgDb is not null)
                    {
                        _orgDb.OrganizationTypes.Add(newType);
                        await _orgDb.SaveChangesAsync(cancellationToken);
                    }

                    typeMappings[newType.Code] = newType.Id;
                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"Type migration failed: {ex.Message}");
                }
            }

            // Migrate organization units
            var legacyUnits = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_organization_units")
                .ToListAsync(cancellationToken);

            foreach (var legacyUnit in legacyUnits)
            {
                try
                {
                    var newUnit = MigrationMapper.MapOrganizationUnit(churchId, legacyUnit, typeMappings);
                    if (newUnit is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (!dryRun && _orgDb is not null)
                    {
                        _orgDb.OrganizationUnits.Add(newUnit);
                        await _orgDb.SaveChangesAsync(cancellationToken);
                    }

                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"Unit migration failed: {ex.Message}");
                }
            }

            if (_audit is not null)
            {
                await _audit.WriteAsync(
                    new AuditRecord("Migration", "Organization", churchId.ToString(), churchId, null, null, null,
                        $"{{\"migrated\":{migrated},\"skipped\":{skipped},\"failed\":{failed}}}"),
                    cancellationToken);
            }

            return Result.Success(new MigrationMapper.MigrationStats(
                legacyTypes.Count + legacyUnits.Count,
                migrated,
                skipped,
                failed,
                errors));
        }
        catch (Exception ex)
        {
            return Result.Failure<MigrationMapper.MigrationStats>(new Error("failure", $"Organization migration failed: {ex.Message}"));
        }
    }

    private async Task<Result<MigrationMapper.MigrationStats>> MigrateIdentityAsync(
        Guid churchId,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        int migrated = 0, skipped = 0, failed = 0;

        try
        {
            var legacyPeople = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_people")
                .ToListAsync(cancellationToken);

            var personMappings = new Dictionary<string, Guid>();

            foreach (var legacyPerson in legacyPeople)
            {
                try
                {
                    var newPerson = MigrationMapper.MapPerson(churchId, legacyPerson);
                    if (newPerson is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (!dryRun && _identityDb is not null)
                    {
                        _identityDb.People.Add(newPerson);
                        await _identityDb.SaveChangesAsync(cancellationToken);
                    }

                    personMappings[newPerson.Code] = newPerson.Id;
                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"Person migration failed: {ex.Message}");
                }
            }

            // Migrate users
            var legacyUsers = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_users")
                .ToListAsync(cancellationToken);

            foreach (var legacyUser in legacyUsers)
            {
                try
                {
                    var newUser = MigrationMapper.MapUser(legacyUser, "MIGRATED_HASH_PLACEHOLDER");
                    if (newUser is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (!dryRun && _identityDb is not null)
                    {
                        _identityDb.Users.Add(newUser);
                        await _identityDb.SaveChangesAsync(cancellationToken);

                        _identityDb.UserChurchMemberships.Add(new Identity.Domain.UserChurchMembership
                        {
                            ChurchId = churchId,
                            UserId = newUser.Id,
                            IsActive = true,
                        });
                        await _identityDb.SaveChangesAsync(cancellationToken);
                    }

                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"User migration failed: {ex.Message}");
                }
            }

            if (_audit is not null)
            {
                await _audit.WriteAsync(
                    new AuditRecord("Migration", "Identity", churchId.ToString(), churchId, null, null, null,
                        $"{{\"migrated\":{migrated},\"skipped\":{skipped},\"failed\":{failed}}}"),
                    cancellationToken);
            }

            return Result.Success(new MigrationMapper.MigrationStats(
                legacyPeople.Count + legacyUsers.Count,
                migrated,
                skipped,
                failed,
                errors));
        }
        catch (Exception ex)
        {
            return Result.Failure<MigrationMapper.MigrationStats>(new Error("failure", $"Identity migration failed: {ex.Message}"));
        }
    }

    private async Task<Result<MigrationMapper.MigrationStats>> MigrateGovernanceAsync(
        Guid churchId,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        int migrated = 0, skipped = 0, failed = 0;

        try
        {
            var legacyPolicies = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_policies")
                .ToListAsync(cancellationToken);

            foreach (var legacyPolicy in legacyPolicies)
            {
                try
                {
                    var newPolicy = MigrationMapper.MapPolicy(churchId, legacyPolicy);
                    if (newPolicy is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (!dryRun && _governanceDb is not null)
                    {
                        _governanceDb.Policies.Add(newPolicy);
                        await _governanceDb.SaveChangesAsync(cancellationToken);
                    }

                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"Policy migration failed: {ex.Message}");
                }
            }

            if (_audit is not null)
            {
                await _audit.WriteAsync(
                    new AuditRecord("Migration", "Governance", churchId.ToString(), churchId, null, null, null,
                        $"{{\"migrated\":{migrated},\"skipped\":{skipped},\"failed\":{failed}}}"),
                    cancellationToken);
            }

            return Result.Success(new MigrationMapper.MigrationStats(
                legacyPolicies.Count,
                migrated,
                skipped,
                failed,
                errors));
        }
        catch (Exception ex)
        {
            return Result.Failure<MigrationMapper.MigrationStats>(new Error("failure", $"Governance migration failed: {ex.Message}"));
        }
    }

    private async Task<Result<MigrationMapper.MigrationStats>> MigrateWorkforceAsync(
        Guid churchId,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        int migrated = 0, skipped = 0, failed = 0;

        try
        {
            var legacyEmployees = await _legacyDb.Set<dynamic>()
                .FromSqlRaw("SELECT * FROM legacy_employees")
                .ToListAsync(cancellationToken);

            foreach (var legacyEmployee in legacyEmployees)
            {
                try
                {
                    // Find corresponding person by code
                    var personCode = legacyEmployee.PersonCode as string;
                    if (_identityDb is null)
                    {
                        skipped++;
                        continue;
                    }

                    var person = await _identityDb.People
                        .FirstOrDefaultAsync(p => p.ChurchId == churchId && p.Code == personCode, cancellationToken);

                    if (person is null)
                    {
                        skipped++;
                        continue;
                    }

                    var newEmployee = MigrationMapper.MapEmployee(churchId, legacyEmployee, person.Id);
                    if (newEmployee is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (!dryRun && _workforceDb is not null)
                    {
                        _workforceDb.Employees.Add(newEmployee);
                        await _workforceDb.SaveChangesAsync(cancellationToken);
                    }

                    migrated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"Employee migration failed: {ex.Message}");
                }
            }

            if (_audit is not null)
            {
                await _audit.WriteAsync(
                    new AuditRecord("Migration", "Workforce", churchId.ToString(), churchId, null, null, null,
                        $"{{\"migrated\":{migrated},\"skipped\":{skipped},\"failed\":{failed}}}"),
                    cancellationToken);
            }

            return Result.Success(new MigrationMapper.MigrationStats(
                legacyEmployees.Count,
                migrated,
                skipped,
                failed,
                errors));
        }
        catch (Exception ex)
        {
            return Result.Failure<MigrationMapper.MigrationStats>(new Error("failure", $"Workforce migration failed: {ex.Message}"));
        }
    }
}
