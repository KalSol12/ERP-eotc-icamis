namespace EotcIcamis.Infrastructure.DataMigration;

/// <summary>
/// Configuration options for connecting to the legacy database for data migration.
/// </summary>
public sealed class LegacyDatabaseOptions
{
    public const string SectionName = "LegacyDatabase";

    /// <summary>Connection string for the legacy database (PostgreSQL).</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Schema name in the legacy database (if applicable).</summary>
    public string? Schema { get; set; }

    /// <summary>Whether to enable detailed logging during migration.</summary>
    public bool EnableDetailedLogging { get; set; } = false;
}
