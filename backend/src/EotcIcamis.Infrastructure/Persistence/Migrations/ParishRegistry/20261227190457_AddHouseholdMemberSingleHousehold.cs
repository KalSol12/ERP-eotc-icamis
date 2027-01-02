using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.ParishRegistry
{
    /// <inheritdoc />
    public partial class AddHouseholdMemberSingleHousehold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_household_members_ChurchId_HouseholdId_PersonId",
                schema: "parish_registry",
                table: "household_members");

            migrationBuilder.CreateIndex(
                name: "IX_household_members_ChurchId_HouseholdId",
                schema: "parish_registry",
                table: "household_members",
                columns: new[] { "ChurchId", "HouseholdId" });

            migrationBuilder.CreateIndex(
                name: "IX_household_members_ChurchId_PersonId",
                schema: "parish_registry",
                table: "household_members",
                columns: new[] { "ChurchId", "PersonId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_household_members_ChurchId_HouseholdId",
                schema: "parish_registry",
                table: "household_members");

            migrationBuilder.DropIndex(
                name: "IX_household_members_ChurchId_PersonId",
                schema: "parish_registry",
                table: "household_members");

            migrationBuilder.CreateIndex(
                name: "IX_household_members_ChurchId_HouseholdId_PersonId",
                schema: "parish_registry",
                table: "household_members",
                columns: new[] { "ChurchId", "HouseholdId", "PersonId" },
                unique: true);
        }
    }
}
