using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.ParishRegistry
{
    /// <inheritdoc />
    public partial class SeparateParishPeople : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "people",
                schema: "parish_registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FatherName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    GrandfatherName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FullName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    FullNameAm = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    Phone = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_people", x => x.Id);
                    table.UniqueConstraint("AK_people_ChurchId_Id", x => new { x.ChurchId, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_people_ChurchId_Code",
                schema: "parish_registry",
                table: "people",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_people_ChurchId_FullName",
                schema: "parish_registry",
                table: "people",
                columns: new[] { "ChurchId", "FullName" });

            // Registry-registered people are independent of Identity's system/staff Person records.
            // Copy every person the registry already refers to into the registry's own table,
            // preserving the identifier so existing references keep working.
            migrationBuilder.Sql(
                """
                INSERT INTO parish_registry.people
                    ("Id", "Code", "FirstName", "FatherName", "GrandfatherName", "FullName", "FullNameAm",
                     "Phone", "Email", "Gender", "DateOfBirth", "IsActive", "ChurchId",
                     "CreatedAtUtc", "CreatedByUserId", "ModifiedAtUtc", "ModifiedByUserId")
                SELECT p."Id", p."Code", p."FirstName", p."FatherName", p."GrandfatherName", p."FullName", p."FullNameAm",
                       p."Phone", p."Email", p."Gender", p."DateOfBirth", p."IsActive", p."ChurchId",
                       p."CreatedAtUtc", p."CreatedByUserId", p."ModifiedAtUtc", p."ModifiedByUserId"
                FROM identity.people p
                WHERE p."Id" IN (
                    SELECT "PersonId" FROM parish_registry.memberships
                    UNION SELECT "PersonId" FROM parish_registry.household_members
                    UNION SELECT "HeadOfHouseholdPersonId" FROM parish_registry.households
                        WHERE "HeadOfHouseholdPersonId" IS NOT NULL
                    UNION SELECT "PersonId" FROM parish_registry.member_profiles
                    UNION SELECT "ConfessorPersonId" FROM parish_registry.member_profiles
                        WHERE "ConfessorPersonId" IS NOT NULL
                    UNION SELECT "PersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "PersonId" IS NOT NULL
                    UNION SELECT "RelatedPersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "RelatedPersonId" IS NOT NULL
                    UNION SELECT "ConfessorPersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "ConfessorPersonId" IS NOT NULL
                    UNION SELECT "MotherPersonId" FROM parish_registry.baptism_register_details
                        WHERE "MotherPersonId" IS NOT NULL
                )
                ON CONFLICT ("Id") DO NOTHING;
                """);

            // Drop from Identity the people the registry alone referred to, so parish registration
            // no longer surfaces on the system/staff People page. Anyone linked to a login account or
            // referenced by another module is kept.
            migrationBuilder.Sql(
                """
                DELETE FROM identity.people p
                WHERE p."Id" IN (
                    SELECT "PersonId" FROM parish_registry.memberships
                    UNION SELECT "PersonId" FROM parish_registry.household_members
                    UNION SELECT "HeadOfHouseholdPersonId" FROM parish_registry.households
                        WHERE "HeadOfHouseholdPersonId" IS NOT NULL
                    UNION SELECT "PersonId" FROM parish_registry.member_profiles
                    UNION SELECT "ConfessorPersonId" FROM parish_registry.member_profiles
                        WHERE "ConfessorPersonId" IS NOT NULL
                    UNION SELECT "PersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "PersonId" IS NOT NULL
                    UNION SELECT "RelatedPersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "RelatedPersonId" IS NOT NULL
                    UNION SELECT "ConfessorPersonId" FROM parish_registry.sacrament_register_entries
                        WHERE "ConfessorPersonId" IS NOT NULL
                    UNION SELECT "MotherPersonId" FROM parish_registry.baptism_register_details
                        WHERE "MotherPersonId" IS NOT NULL
                )
                AND NOT EXISTS (SELECT 1 FROM identity.user_church_memberships m WHERE m."PersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM organization.committee_memberships c WHERE c."PersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM organization.position_assignments a WHERE a."PersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM workforce.employees e WHERE e."PersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM governance.board_meetings b WHERE b."CalledByPersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM governance.meeting_decisions d
                        WHERE d."ProposedByPersonId" = p."Id" OR d."SecondedByPersonId" = p."Id"
                           OR d."ActionAssignedToPersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM governance.compliance_records r
                        WHERE r."ResponsiblePersonId" = p."Id" OR r."VerifiedByPersonId" = p."Id")
                AND NOT EXISTS (SELECT 1 FROM governance.correspondence x WHERE x."AssignedToPersonId" = p."Id");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Best-effort restore of registry-registered people into Identity before the table goes.
            migrationBuilder.Sql(
                """
                INSERT INTO identity.people
                    ("Id", "Code", "FirstName", "FatherName", "GrandfatherName", "FullName", "FullNameAm",
                     "Phone", "Email", "Gender", "DateOfBirth", "IsActive", "ChurchId",
                     "CreatedAtUtc", "CreatedByUserId", "ModifiedAtUtc", "ModifiedByUserId")
                SELECT "Id", "Code", "FirstName", "FatherName", "GrandfatherName", "FullName", "FullNameAm",
                       "Phone", "Email", "Gender", "DateOfBirth", "IsActive", "ChurchId",
                       "CreatedAtUtc", "CreatedByUserId", "ModifiedAtUtc", "ModifiedByUserId"
                FROM parish_registry.people
                ON CONFLICT ("Id") DO NOTHING;
                """);

            migrationBuilder.DropTable(
                name: "people",
                schema: "parish_registry");
        }
    }
}
