using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Identity
{
    /// <inheritdoc />
    public partial class AddIdentityAccessExpiryScopeAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ExpiresAtUtc",
                schema: "identity",
                table: "user_role_assignments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsOrganizationWide",
                schema: "identity",
                table: "scope_assignments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "role_permission_changes",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permission_changes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_role_permission_changes_permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalSchema: "identity",
                        principalTable: "permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_role_permission_changes_roles_ChurchId_RoleId",
                        columns: x => new { x.ChurchId, x.RoleId },
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "scope_assignment_changes",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserRoleAssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    IncludeDescendants = table.Column<bool>(type: "boolean", nullable: false),
                    IsOrganizationWide = table.Column<bool>(type: "boolean", nullable: false),
                    ChangeKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scope_assignment_changes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_scope_assignment_changes_user_role_assignments_ChurchId_Use~",
                        columns: x => new { x.ChurchId, x.UserRoleAssignmentId },
                        principalSchema: "identity",
                        principalTable: "user_role_assignments",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_scope_assignments_scope_shape",
                schema: "identity",
                table: "scope_assignments",
                sql: "(\"IsOrganizationWide\" = TRUE AND \"OrganizationUnitId\" = '00000000-0000-0000-0000-000000000000') OR (\"IsOrganizationWide\" = FALSE AND \"OrganizationUnitId\" <> '00000000-0000-0000-0000-000000000000')");

            migrationBuilder.CreateIndex(
                name: "IX_role_permission_changes_ChurchId_RoleId_CreatedAtUtc",
                schema: "identity",
                table: "role_permission_changes",
                columns: new[] { "ChurchId", "RoleId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_role_permission_changes_PermissionId",
                schema: "identity",
                table: "role_permission_changes",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_scope_assignment_changes_ChurchId_UserRoleAssignmentId_Crea~",
                schema: "identity",
                table: "scope_assignment_changes",
                columns: new[] { "ChurchId", "UserRoleAssignmentId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "role_permission_changes",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "scope_assignment_changes",
                schema: "identity");

            migrationBuilder.DropCheckConstraint(
                name: "CK_scope_assignments_scope_shape",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropColumn(
                name: "IsOrganizationWide",
                schema: "identity",
                table: "scope_assignments");
        }
    }
}
