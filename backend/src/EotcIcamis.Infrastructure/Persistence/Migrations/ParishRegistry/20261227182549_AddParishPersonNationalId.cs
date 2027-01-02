using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.ParishRegistry
{
    /// <inheritdoc />
    public partial class AddParishPersonNationalId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NationalId",
                schema: "parish_registry",
                table: "people",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_people_ChurchId_NationalId",
                schema: "parish_registry",
                table: "people",
                columns: new[] { "ChurchId", "NationalId" },
                unique: true,
                filter: "\"NationalId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_people_ChurchId_NationalId",
                schema: "parish_registry",
                table: "people");

            migrationBuilder.DropColumn(
                name: "NationalId",
                schema: "parish_registry",
                table: "people");
        }
    }
}
