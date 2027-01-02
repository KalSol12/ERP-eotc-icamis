using Npgsql;

var connString = "Host=localhost;Port=5432;Database=eotc_icamis;Username=postgres;Password=kal@1213";

using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

var sql = @"
ALTER TABLE parish_registry.membership_status_entries
ADD COLUMN IF NOT EXISTS ""Reason"" character varying(500);
";

using var cmd = new NpgsqlCommand(sql, conn);
await cmd.ExecuteNonQueryAsync();

Console.WriteLine("Migration applied successfully: Added Reason column to membership_status_entries");
