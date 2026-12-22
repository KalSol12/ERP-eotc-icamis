using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.ParishRegistry
{
    /// <inheritdoc />
    public partial class InitialParishRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "parish_registry");

            migrationBuilder.CreateTable(
                name: "households",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HeadOfHouseholdPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_households", x => x.Id);
                    table.UniqueConstraint("AK_households_ChurchId_Id", x => new { x.ChurchId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "household_members",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Relationship = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_household_members_households_ChurchId_HouseholdId",
                        columns: x => new { x.ChurchId, x.HouseholdId },
                        principalSchema: "parish_registry",
                        principalTable: "households",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "memberships",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: true),
                    MemberNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    JoinedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memberships", x => x.Id);
                    table.UniqueConstraint("AK_memberships_ChurchId_Id", x => new { x.ChurchId, x.Id });
                    table.ForeignKey(
                        name: "FK_memberships_households_ChurchId_HouseholdId",
                        columns: x => new { x.ChurchId, x.HouseholdId },
                        principalSchema: "parish_registry",
                        principalTable: "households",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sacrament_register_entries",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelatedPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Location = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Officiant = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CorrectsEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CorrectionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sacrament_register_entries", x => x.Id);
                    table.UniqueConstraint("AK_sacrament_register_entries_ChurchId_Id", x => new { x.ChurchId, x.Id });
                    table.ForeignKey(
                        name: "FK_sacrament_register_entries_households_ChurchId_HouseholdId",
                        columns: x => new { x.ChurchId, x.HouseholdId },
                        principalSchema: "parish_registry",
                        principalTable: "households",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sacrament_register_entries_sacrament_register_entries_Churc~",
                        columns: x => new { x.ChurchId, x.CorrectsEntryId },
                        principalSchema: "parish_registry",
                        principalTable: "sacrament_register_entries",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_status_entries",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_status_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_membership_status_entries_memberships_ChurchId_MembershipId",
                        columns: x => new { x.ChurchId, x.MembershipId },
                        principalSchema: "parish_registry",
                        principalTable: "memberships",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_unit_terms",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_unit_terms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_membership_unit_terms_memberships_ChurchId_MembershipId",
                        columns: x => new { x.ChurchId, x.MembershipId },
                        principalSchema: "parish_registry",
                        principalTable: "memberships",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_household_members_ChurchId_HouseholdId_PersonId",
                schema: "parish_registry",
                table: "household_members",
                columns: new[] { "ChurchId", "HouseholdId", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_households_ChurchId_HouseholdNumber",
                schema: "parish_registry",
                table: "households",
                columns: new[] { "ChurchId", "HouseholdNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membership_status_entries_ChurchId_MembershipId_EffectiveDa~",
                schema: "parish_registry",
                table: "membership_status_entries",
                columns: new[] { "ChurchId", "MembershipId", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "UX_open_membership_unit",
                schema: "parish_registry",
                table: "membership_unit_terms",
                columns: new[] { "ChurchId", "MembershipId", "OrganizationUnitId" },
                unique: true,
                filter: "\"EndDate\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_memberships_ChurchId_HouseholdId",
                schema: "parish_registry",
                table: "memberships",
                columns: new[] { "ChurchId", "HouseholdId" });

            migrationBuilder.CreateIndex(
                name: "IX_memberships_ChurchId_MemberNumber",
                schema: "parish_registry",
                table: "memberships",
                columns: new[] { "ChurchId", "MemberNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memberships_ChurchId_PersonId_Status",
                schema: "parish_registry",
                table: "memberships",
                columns: new[] { "ChurchId", "PersonId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_active_parish_membership",
                schema: "parish_registry",
                table: "memberships",
                columns: new[] { "ChurchId", "PersonId" },
                unique: true,
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_sacrament_register_entries_ChurchId_CorrectsEntryId",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                columns: new[] { "ChurchId", "CorrectsEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_sacrament_register_entries_ChurchId_EntryNumber",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                columns: new[] { "ChurchId", "EntryNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sacrament_register_entries_ChurchId_HouseholdId",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                columns: new[] { "ChurchId", "HouseholdId" });

            migrationBuilder.CreateIndex(
                name: "IX_sacrament_register_entries_ChurchId_PersonId_EventDate",
                schema: "parish_registry",
                table: "sacrament_register_entries",
                columns: new[] { "ChurchId", "PersonId", "EventDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "household_members",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "membership_status_entries",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "membership_unit_terms",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "sacrament_register_entries",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "memberships",
                schema: "parish_registry");

            migrationBuilder.DropTable(
                name: "households",
                schema: "parish_registry");
        }
    }
}
