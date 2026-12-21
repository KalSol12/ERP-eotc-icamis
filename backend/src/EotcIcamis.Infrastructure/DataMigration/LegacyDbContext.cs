using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.DataMigration;

/// <summary>
/// Separate DbContext for reading from the legacy database during migration.
/// This context is read-only and does not participate in the main transaction.
/// Currently supports PostgreSQL only.
/// </summary>
public class LegacyDbContext : DbContext
{
    private readonly string _connectionString;

    public LegacyDbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.UseNpgsql(_connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // The legacy schema is assumed to match the source system's structure.
        // These mappings should be customized based on the actual legacy database schema.
        // This is a placeholder - the actual entity mappings should be defined
        // based on the legacy system's table structure.
    }
}
