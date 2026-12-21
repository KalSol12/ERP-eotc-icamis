using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Audit
{
    /// <inheritdoc />
    public partial class AuditAppendOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Blueprint section 9.5: audit entries are never updated or deleted. Enforced at the
            // store so that no client, ORM or ad-hoc query can rewrite history.
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION audit.prevent_audit_entry_mutation()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    RAISE EXCEPTION 'audit.audit_entries is append-only (% is not permitted)', TG_OP
                        USING ERRCODE = '55000';
                END;
                $$;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER audit_entries_append_only
                    BEFORE UPDATE OR DELETE ON audit.audit_entries
                    FOR EACH ROW
                    EXECUTE FUNCTION audit.prevent_audit_entry_mutation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS audit_entries_append_only ON audit.audit_entries;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS audit.prevent_audit_entry_mutation();");
        }
    }
}
