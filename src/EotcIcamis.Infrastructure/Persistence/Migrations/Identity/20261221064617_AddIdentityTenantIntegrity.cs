using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Identity
{
    /// <inheritdoc />
    public partial class AddIdentityTenantIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_permissions_actions_ActionId",
                schema: "identity",
                table: "permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_permissions_pages_PageId",
                schema: "identity",
                table: "permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_permissions_PermissionId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_roles_RoleId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_scope_assignments_user_role_assignments_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_roles_RoleId",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_RoleId",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_church_memberships_ChurchId_UserId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropIndex(
                name: "IX_user_church_memberships_UserId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropIndex(
                name: "IX_scope_assignments_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_user_role_assignments_ChurchId_Id",
                schema: "identity",
                table: "user_role_assignments",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_user_church_memberships_ChurchId_UserId",
                schema: "identity",
                table: "user_church_memberships",
                columns: new[] { "ChurchId", "UserId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_roles_ChurchId_Id",
                schema: "identity",
                table: "roles",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_people_ChurchId_Id",
                schema: "identity",
                table: "people",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_ChurchId_RoleId",
                schema: "identity",
                table: "user_role_assignments",
                columns: new[] { "ChurchId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_user_church_memberships_ChurchId_PersonId",
                schema: "identity",
                table: "user_church_memberships",
                columns: new[] { "ChurchId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_user_church_memberships_UserId",
                schema: "identity",
                table: "user_church_memberships",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_ChurchId_RoleId",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "ChurchId", "RoleId" });

            migrationBuilder.AddForeignKey(
                name: "FK_permissions_actions_ActionId",
                schema: "identity",
                table: "permissions",
                column: "ActionId",
                principalSchema: "identity",
                principalTable: "actions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_permissions_pages_PageId",
                schema: "identity",
                table: "permissions",
                column: "PageId",
                principalSchema: "identity",
                principalTable: "pages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_role_permissions_permissions_PermissionId",
                schema: "identity",
                table: "role_permissions",
                column: "PermissionId",
                principalSchema: "identity",
                principalTable: "permissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_role_permissions_roles_ChurchId_RoleId",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "ChurchId", "RoleId" },
                principalSchema: "identity",
                principalTable: "roles",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_scope_assignments_user_role_assignments_ChurchId_UserRoleAs~",
                schema: "identity",
                table: "scope_assignments",
                columns: new[] { "ChurchId", "UserRoleAssignmentId" },
                principalSchema: "identity",
                principalTable: "user_role_assignments",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_church_memberships_people_ChurchId_PersonId",
                schema: "identity",
                table: "user_church_memberships",
                columns: new[] { "ChurchId", "PersonId" },
                principalSchema: "identity",
                principalTable: "people",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_roles_ChurchId_RoleId",
                schema: "identity",
                table: "user_role_assignments",
                columns: new[] { "ChurchId", "RoleId" },
                principalSchema: "identity",
                principalTable: "roles",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_user_church_memberships_ChurchId_User~",
                schema: "identity",
                table: "user_role_assignments",
                columns: new[] { "ChurchId", "UserId" },
                principalSchema: "identity",
                principalTable: "user_church_memberships",
                principalColumns: new[] { "ChurchId", "UserId" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_permissions_actions_ActionId",
                schema: "identity",
                table: "permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_permissions_pages_PageId",
                schema: "identity",
                table: "permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_permissions_PermissionId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_roles_ChurchId_RoleId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_scope_assignments_user_role_assignments_ChurchId_UserRoleAs~",
                schema: "identity",
                table: "scope_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_church_memberships_people_ChurchId_PersonId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_roles_ChurchId_RoleId",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_user_church_memberships_ChurchId_User~",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_user_role_assignments_ChurchId_Id",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_ChurchId_RoleId",
                schema: "identity",
                table: "user_role_assignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_user_church_memberships_ChurchId_UserId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropIndex(
                name: "IX_user_church_memberships_ChurchId_PersonId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropIndex(
                name: "IX_user_church_memberships_UserId",
                schema: "identity",
                table: "user_church_memberships");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_roles_ChurchId_Id",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "IX_role_permissions_ChurchId_RoleId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_people_ChurchId_Id",
                schema: "identity",
                table: "people");

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                schema: "identity",
                table: "user_church_memberships",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_RoleId",
                schema: "identity",
                table: "user_role_assignments",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_user_church_memberships_ChurchId_UserId",
                schema: "identity",
                table: "user_church_memberships",
                columns: new[] { "ChurchId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_church_memberships_UserId",
                schema: "identity",
                table: "user_church_memberships",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_scope_assignments_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments",
                column: "UserRoleAssignmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_permissions_actions_ActionId",
                schema: "identity",
                table: "permissions",
                column: "ActionId",
                principalSchema: "identity",
                principalTable: "actions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_permissions_pages_PageId",
                schema: "identity",
                table: "permissions",
                column: "PageId",
                principalSchema: "identity",
                principalTable: "pages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_role_permissions_permissions_PermissionId",
                schema: "identity",
                table: "role_permissions",
                column: "PermissionId",
                principalSchema: "identity",
                principalTable: "permissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_role_permissions_roles_RoleId",
                schema: "identity",
                table: "role_permissions",
                column: "RoleId",
                principalSchema: "identity",
                principalTable: "roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_scope_assignments_user_role_assignments_UserRoleAssignmentId",
                schema: "identity",
                table: "scope_assignments",
                column: "UserRoleAssignmentId",
                principalSchema: "identity",
                principalTable: "user_role_assignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_roles_RoleId",
                schema: "identity",
                table: "user_role_assignments",
                column: "RoleId",
                principalSchema: "identity",
                principalTable: "roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
