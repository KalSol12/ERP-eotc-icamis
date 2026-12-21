using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Organization
{
    /// <inheritdoc />
    public partial class AddOrganizationTenantIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_committee_memberships_committees_CommitteeId",
                schema: "organization",
                table: "committee_memberships");

            migrationBuilder.DropForeignKey(
                name: "FK_committees_organization_units_OrganizationUnitId",
                schema: "organization",
                table: "committees");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_type_modules_organization_types_OrganizationTy~",
                schema: "organization",
                table: "organization_type_modules");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_units_organization_types_OrganizationTypeId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_units_organization_units_ParentId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropForeignKey(
                name: "FK_position_assignments_organization_units_OrganizationUnitId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_position_assignments_positions_PositionId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropIndex(
                name: "IX_position_assignments_OrganizationUnitId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropIndex(
                name: "IX_position_assignments_PositionId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropIndex(
                name: "IX_organization_units_OrganizationTypeId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropIndex(
                name: "IX_organization_units_ParentId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropIndex(
                name: "IX_organization_type_modules_OrganizationTypeId",
                schema: "organization",
                table: "organization_type_modules");

            migrationBuilder.DropIndex(
                name: "IX_committees_OrganizationUnitId",
                schema: "organization",
                table: "committees");

            migrationBuilder.DropIndex(
                name: "IX_committee_memberships_CommitteeId",
                schema: "organization",
                table: "committee_memberships");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_positions_ChurchId_Id",
                schema: "organization",
                table: "positions",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_organization_units_ChurchId_Id",
                schema: "organization",
                table: "organization_units",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_organization_types_ChurchId_Id",
                schema: "organization",
                table: "organization_types",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_committees_ChurchId_Id",
                schema: "organization",
                table: "committees",
                columns: new[] { "ChurchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_positions_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "positions",
                columns: new[] { "ChurchId", "OrganizationTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_position_assignments_ChurchId_PositionId",
                schema: "organization",
                table: "position_assignments",
                columns: new[] { "ChurchId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_units_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "organization_units",
                columns: new[] { "ChurchId", "OrganizationTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_units_ChurchId_ParentId",
                schema: "organization",
                table: "organization_units",
                columns: new[] { "ChurchId", "ParentId" });

            migrationBuilder.CreateIndex(
                name: "IX_committees_ChurchId_OrganizationUnitId",
                schema: "organization",
                table: "committees",
                columns: new[] { "ChurchId", "OrganizationUnitId" });

            migrationBuilder.AddForeignKey(
                name: "FK_church_module_enablements_churches_ChurchId",
                schema: "organization",
                table: "church_module_enablements",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_committee_memberships_churches_ChurchId",
                schema: "organization",
                table: "committee_memberships",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_committee_memberships_committees_ChurchId_CommitteeId",
                schema: "organization",
                table: "committee_memberships",
                columns: new[] { "ChurchId", "CommitteeId" },
                principalSchema: "organization",
                principalTable: "committees",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_committees_churches_ChurchId",
                schema: "organization",
                table: "committees",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_committees_organization_units_ChurchId_OrganizationUnitId",
                schema: "organization",
                table: "committees",
                columns: new[] { "ChurchId", "OrganizationUnitId" },
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_type_modules_churches_ChurchId",
                schema: "organization",
                table: "organization_type_modules",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_type_modules_organization_types_ChurchId_Organ~",
                schema: "organization",
                table: "organization_type_modules",
                columns: new[] { "ChurchId", "OrganizationTypeId" },
                principalSchema: "organization",
                principalTable: "organization_types",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_types_churches_ChurchId",
                schema: "organization",
                table: "organization_types",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_units_churches_ChurchId",
                schema: "organization",
                table: "organization_units",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_units_organization_types_ChurchId_Organization~",
                schema: "organization",
                table: "organization_units",
                columns: new[] { "ChurchId", "OrganizationTypeId" },
                principalSchema: "organization",
                principalTable: "organization_types",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_units_organization_units_ChurchId_ParentId",
                schema: "organization",
                table: "organization_units",
                columns: new[] { "ChurchId", "ParentId" },
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_position_assignments_churches_ChurchId",
                schema: "organization",
                table: "position_assignments",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_position_assignments_organization_units_ChurchId_Organizati~",
                schema: "organization",
                table: "position_assignments",
                columns: new[] { "ChurchId", "OrganizationUnitId" },
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_position_assignments_positions_ChurchId_PositionId",
                schema: "organization",
                table: "position_assignments",
                columns: new[] { "ChurchId", "PositionId" },
                principalSchema: "organization",
                principalTable: "positions",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_positions_churches_ChurchId",
                schema: "organization",
                table: "positions",
                column: "ChurchId",
                principalSchema: "organization",
                principalTable: "churches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_positions_organization_types_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "positions",
                columns: new[] { "ChurchId", "OrganizationTypeId" },
                principalSchema: "organization",
                principalTable: "organization_types",
                principalColumns: new[] { "ChurchId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_church_module_enablements_churches_ChurchId",
                schema: "organization",
                table: "church_module_enablements");

            migrationBuilder.DropForeignKey(
                name: "FK_committee_memberships_churches_ChurchId",
                schema: "organization",
                table: "committee_memberships");

            migrationBuilder.DropForeignKey(
                name: "FK_committee_memberships_committees_ChurchId_CommitteeId",
                schema: "organization",
                table: "committee_memberships");

            migrationBuilder.DropForeignKey(
                name: "FK_committees_churches_ChurchId",
                schema: "organization",
                table: "committees");

            migrationBuilder.DropForeignKey(
                name: "FK_committees_organization_units_ChurchId_OrganizationUnitId",
                schema: "organization",
                table: "committees");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_type_modules_churches_ChurchId",
                schema: "organization",
                table: "organization_type_modules");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_type_modules_organization_types_ChurchId_Organ~",
                schema: "organization",
                table: "organization_type_modules");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_types_churches_ChurchId",
                schema: "organization",
                table: "organization_types");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_units_churches_ChurchId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_units_organization_types_ChurchId_Organization~",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropForeignKey(
                name: "FK_organization_units_organization_units_ChurchId_ParentId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropForeignKey(
                name: "FK_position_assignments_churches_ChurchId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_position_assignments_organization_units_ChurchId_Organizati~",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_position_assignments_positions_ChurchId_PositionId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_positions_churches_ChurchId",
                schema: "organization",
                table: "positions");

            migrationBuilder.DropForeignKey(
                name: "FK_positions_organization_types_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "positions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_positions_ChurchId_Id",
                schema: "organization",
                table: "positions");

            migrationBuilder.DropIndex(
                name: "IX_positions_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "positions");

            migrationBuilder.DropIndex(
                name: "IX_position_assignments_ChurchId_PositionId",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_organization_units_ChurchId_Id",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropIndex(
                name: "IX_organization_units_ChurchId_OrganizationTypeId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropIndex(
                name: "IX_organization_units_ChurchId_ParentId",
                schema: "organization",
                table: "organization_units");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_organization_types_ChurchId_Id",
                schema: "organization",
                table: "organization_types");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_committees_ChurchId_Id",
                schema: "organization",
                table: "committees");

            migrationBuilder.DropIndex(
                name: "IX_committees_ChurchId_OrganizationUnitId",
                schema: "organization",
                table: "committees");

            migrationBuilder.CreateIndex(
                name: "IX_position_assignments_OrganizationUnitId",
                schema: "organization",
                table: "position_assignments",
                column: "OrganizationUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_position_assignments_PositionId",
                schema: "organization",
                table: "position_assignments",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_units_OrganizationTypeId",
                schema: "organization",
                table: "organization_units",
                column: "OrganizationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_units_ParentId",
                schema: "organization",
                table: "organization_units",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_type_modules_OrganizationTypeId",
                schema: "organization",
                table: "organization_type_modules",
                column: "OrganizationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_committees_OrganizationUnitId",
                schema: "organization",
                table: "committees",
                column: "OrganizationUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_committee_memberships_CommitteeId",
                schema: "organization",
                table: "committee_memberships",
                column: "CommitteeId");

            migrationBuilder.AddForeignKey(
                name: "FK_committee_memberships_committees_CommitteeId",
                schema: "organization",
                table: "committee_memberships",
                column: "CommitteeId",
                principalSchema: "organization",
                principalTable: "committees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_committees_organization_units_OrganizationUnitId",
                schema: "organization",
                table: "committees",
                column: "OrganizationUnitId",
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_type_modules_organization_types_OrganizationTy~",
                schema: "organization",
                table: "organization_type_modules",
                column: "OrganizationTypeId",
                principalSchema: "organization",
                principalTable: "organization_types",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_units_organization_types_OrganizationTypeId",
                schema: "organization",
                table: "organization_units",
                column: "OrganizationTypeId",
                principalSchema: "organization",
                principalTable: "organization_types",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_organization_units_organization_units_ParentId",
                schema: "organization",
                table: "organization_units",
                column: "ParentId",
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_position_assignments_organization_units_OrganizationUnitId",
                schema: "organization",
                table: "position_assignments",
                column: "OrganizationUnitId",
                principalSchema: "organization",
                principalTable: "organization_units",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_position_assignments_positions_PositionId",
                schema: "organization",
                table: "position_assignments",
                column: "PositionId",
                principalSchema: "organization",
                principalTable: "positions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
