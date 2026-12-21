using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Audit
{
    /// <inheritdoc />
    public partial class AddAuditActivityIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_audit_entries_ChurchId_ActorUserId_OccurredAtUtc",
                schema: "audit",
                table: "audit_entries",
                columns: new[] { "ChurchId", "ActorUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_entries_WorkflowInstanceId",
                schema: "audit",
                table: "audit_entries",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_audit_entries_ChurchId_ActorUserId_OccurredAtUtc",
                schema: "audit",
                table: "audit_entries");

            migrationBuilder.DropIndex(
                name: "IX_audit_entries_WorkflowInstanceId",
                schema: "audit",
                table: "audit_entries");
        }
    }
}
