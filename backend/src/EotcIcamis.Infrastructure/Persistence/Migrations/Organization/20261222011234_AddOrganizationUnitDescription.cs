using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Organization
{
    /// <inheritdoc />
    public partial class AddOrganizationUnitDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "organization",
                table: "organization_units",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                schema: "organization",
                table: "organization_units");
        }
    }
}
