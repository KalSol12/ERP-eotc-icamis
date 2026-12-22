using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Organization
{
    /// <inheritdoc />
    public partial class AddActiveOrganizationTermUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_active_position_assignment",
                schema: "organization",
                table: "position_assignments",
                columns: new[] { "ChurchId", "OrganizationUnitId", "PositionId", "PersonId" },
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "UX_active_committee_membership",
                schema: "organization",
                table: "committee_memberships",
                columns: new[] { "ChurchId", "CommitteeId", "PersonId" },
                unique: true,
                filter: "\"IsActive\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_active_position_assignment",
                schema: "organization",
                table: "position_assignments");

            migrationBuilder.DropIndex(
                name: "UX_active_committee_membership",
                schema: "organization",
                table: "committee_memberships");
        }
    }
}
