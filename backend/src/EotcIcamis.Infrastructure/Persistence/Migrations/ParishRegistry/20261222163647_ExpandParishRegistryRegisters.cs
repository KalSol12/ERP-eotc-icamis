using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.ParishRegistry
{
    /// <inheritdoc />
    public partial class ExpandParishRegistryRegisters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChristianName",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConfessorName",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConfessorPersonId",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegacySerialNumber",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                schema: "parish_registry",
                table: "households",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kebele",
                schema: "parish_registry",
                table: "households",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubCity",
                schema: "parish_registry",
                table: "households",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "baptism_register_details",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SacramentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MotherPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    MotherName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BirthCertificateNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_baptism_register_details", x => x.Id);
                    table.ForeignKey(
                        name: "FK_baptism_register_details_sacrament_register_entries_ChurchI~",
                        columns: x => new { x.ChurchId, x.SacramentEntryId },
                        principalSchema: "parish_registry",
                        principalTable: "sacrament_register_entries",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "convert_baptism_register_details",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SacramentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AgeAtBaptism = table.Column<int>(type: "integer", nullable: true),
                    PreviousDenomination = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SubCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Kebele = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convert_baptism_register_details", x => x.Id);
                    table.ForeignKey(
                        name: "FK_convert_baptism_register_details_sacrament_register_entries~",
                        columns: x => new { x.ChurchId, x.SacramentEntryId },
                        principalSchema: "parish_registry",
                        principalTable: "sacrament_register_entries",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "death_burial_register_details",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SacramentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AgeAtDeath = table.Column<int>(type: "integer", nullable: true),
                    DeathDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BurialDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CauseOfDeath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NextOfKinName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NextOfKinRelationship = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    NextOfKinPhone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_death_burial_register_details", x => x.Id);
                    table.ForeignKey(
                        name: "FK_death_burial_register_details_sacrament_register_entries_Ch~",
                        columns: x => new { x.ChurchId, x.SacramentEntryId },
                        principalSchema: "parish_registry",
                        principalTable: "sacrament_register_entries",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "marriage_register_details",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SacramentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroomChristianName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BrideChristianName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    MarriageCertificateNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marriage_register_details", x => x.Id);
                    table.ForeignKey(
                        name: "FK_marriage_register_details_sacrament_register_entries_Church~",
                        columns: x => new { x.ChurchId, x.SacramentEntryId },
                        principalSchema: "parish_registry",
                        principalTable: "sacrament_register_entries",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "member_profiles",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChristianName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    MaritalStatus = table.Column<int>(type: "integer", nullable: false),
                    ConfessorPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfessorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    EducationLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FieldOfStudy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Occupation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SubCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Kebele = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SecondaryPhone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    LegacyFamilySize = table.Column<int>(type: "integer", nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_profiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_baptism_register_details_ChurchId_SacramentEntryId",
                schema: "parish_registry",
                table: "baptism_register_details",
                columns: new[] { "ChurchId", "SacramentEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_convert_baptism_register_details_ChurchId_SacramentEntryId",
                schema: "parish_registry",
                table: "convert_baptism_register_details",
                columns: new[] { "ChurchId", "SacramentEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_death_burial_register_details_ChurchId_SacramentEntryId",
                schema: "parish_registry",
                table: "death_burial_register_details",
                columns: new[] { "ChurchId", "SacramentEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_marriage_register_details_ChurchId_SacramentEntryId",
                schema: "parish_registry",
                table: "marriage_register_details",
                columns: new[] { "ChurchId", "SacramentEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_member_profiles_ChurchId_ChristianName",
                schema: "parish_registry",
                table: "member_profiles",
                columns: new[] { "ChurchId", "ChristianName" });

            migrationBuilder.CreateIndex(
                name: "IX_member_profiles_ChurchId_PersonId",
                schema: "parish_registry",
                table: "member_profiles",
                columns: new[] { "ChurchId", "PersonId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "baptism_register_details",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "convert_baptism_register_details",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "death_burial_register_details",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "marriage_register_details",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "member_profiles",
                schema: "parish_registry");

            migrationBuilder.DropColumn(
                name: "ChristianName",
                schema: "parish_registry",
                table: "sacrament_register_entries");

            migrationBuilder.DropColumn(
                name: "ConfessorName",
                schema: "parish_registry",
                table: "sacrament_register_entries");

            migrationBuilder.DropColumn(
                name: "ConfessorPersonId",
                schema: "parish_registry",
                table: "sacrament_register_entries");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                schema: "parish_registry",
                table: "sacrament_register_entries");

            migrationBuilder.DropColumn(
                name: "LegacySerialNumber",
                schema: "parish_registry",
                table: "sacrament_register_entries");

            migrationBuilder.DropColumn(
                name: "City",
                schema: "parish_registry",
                table: "households");

            migrationBuilder.DropColumn(
                name: "Kebele",
                schema: "parish_registry",
                table: "households");

            migrationBuilder.DropColumn(
                name: "SubCity",
                schema: "parish_registry",
                table: "households");
        }
    }
}
