using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Identity
{
    /// <inheritdoc />
    public partial class AddScopeAssignmentUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_scope_assignments_ChurchId_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.CreateIndex(
                name: "IX_scope_assignments_ChurchId_UserRoleAssignmentId_Organizatio~",
                schema: "identity",
                table: "scope_assignments",
                columns: new[] { "ChurchId", "UserRoleAssignmentId", "OrganizationUnitId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_scope_assignments_ChurchId_UserRoleAssignmentId_Organizatio~",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.CreateIndex(
                name: "IX_scope_assignments_ChurchId_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments",
                columns: new[] { "ChurchId", "UserRoleAssignmentId" });
        }
    }
}
