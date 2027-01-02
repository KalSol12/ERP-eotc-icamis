using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Identity
{
    /// <inheritdoc />
    public partial class AddPersonNationalId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NationalId",
                schema: "identity",
                table: "people",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_people_ChurchId_NationalId",
                schema: "identity",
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
                schema: "identity",
                table: "people");

            migrationBuilder.DropColumn(
                name: "NationalId",
                schema: "identity",
                table: "people");
        }
    }
}
