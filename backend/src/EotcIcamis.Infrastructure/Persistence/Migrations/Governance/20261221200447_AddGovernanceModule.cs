using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Governance
{
    /// <inheritdoc />
    public partial class AddGovernanceModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "governance");

            migrationBuilder.CreateTable(
                name: "board_meetings",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TitleAm = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    MeetingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Location = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    LocationAm = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: true),
                    CalledByPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Agenda = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    Minutes = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                    AttendeeCount = table.Column<int>(type: "integer", nullable: false),
                    DecisionCount = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_board_meetings", x => x.Id);
                    table.UniqueConstraint("AK_board_meetings_ChurchId_Id", x => new { x.ChurchId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "correspondence",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Direction = table.Column<int>(type: "integer", nullable: false),
                    Subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Sender = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Recipient = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CorrespondenceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedToPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DocumentReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_correspondence", x => x.Id);
                    table.UniqueConstraint("AK_correspondence_ChurchId_Id", x => new { x.ChurchId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "policies",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TitleAm = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SupersedesPolicyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_policies", x => x.Id);
                    table.UniqueConstraint("AK_policies_ChurchId_Id", x => new { x.ChurchId, x.Id });
                    table.ForeignKey(
                        name: "FK_policies_policies_ChurchId_SupersedesPolicyId",
                        columns: x => new { x.ChurchId, x.SupersedesPolicyId },
                        principalSchema: "governance",
                        principalTable: "policies",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "records",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    RecordType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RecordDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    StorageReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RetentionUntilDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsRestricted = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_records", x => x.Id);
                    table.UniqueConstraint("AK_records_ChurchId_Id", x => new { x.ChurchId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "meeting_decisions",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TitleAm = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    BoardMeetingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DecisionText = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    VotingResult = table.Column<int>(type: "integer", nullable: false),
                    VotesInFavor = table.Column<int>(type: "integer", nullable: false),
                    VotesAgainst = table.Column<int>(type: "integer", nullable: false),
                    Abstentions = table.Column<int>(type: "integer", nullable: false),
                    ProposedByPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    SecondedByPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequiresAction = table.Column<bool>(type: "boolean", nullable: false),
                    ActionAssignedToPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActionDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ActionCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meeting_decisions", x => x.Id);
                    table.UniqueConstraint("AK_meeting_decisions_ChurchId_Id", x => new { x.ChurchId, x.Id });
                    table.ForeignKey(
                        name: "FK_meeting_decisions_board_meetings_ChurchId_BoardMeetingId",
                        columns: x => new { x.ChurchId, x.BoardMeetingId },
                        principalSchema: "governance",
                        principalTable: "board_meetings",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_records",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TitleAm = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Requirement = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PolicyId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CompliedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ResponsiblePersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    VerifiedByPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Evidence = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RecurrenceFrequency = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    NextDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ChurchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_records", x => x.Id);
                    table.UniqueConstraint("AK_compliance_records_ChurchId_Id", x => new { x.ChurchId, x.Id });
                    table.ForeignKey(
                        name: "FK_compliance_records_policies_ChurchId_PolicyId",
                        columns: x => new { x.ChurchId, x.PolicyId },
                        principalSchema: "governance",
                        principalTable: "policies",
                        principalColumns: new[] { "ChurchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_board_meetings_ChurchId_Code",
                schema: "governance",
                table: "board_meetings",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_board_meetings_ChurchId_MeetingDate",
                schema: "governance",
                table: "board_meetings",
                columns: new[] { "ChurchId", "MeetingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_records_ChurchId_Code",
                schema: "governance",
                table: "compliance_records",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_records_ChurchId_DueDate",
                schema: "governance",
                table: "compliance_records",
                columns: new[] { "ChurchId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_records_ChurchId_PolicyId",
                schema: "governance",
                table: "compliance_records",
                columns: new[] { "ChurchId", "PolicyId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_records_ChurchId_Status",
                schema: "governance",
                table: "compliance_records",
                columns: new[] { "ChurchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_correspondence_ChurchId_CorrespondenceDate",
                schema: "governance",
                table: "correspondence",
                columns: new[] { "ChurchId", "CorrespondenceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_correspondence_ChurchId_ReferenceNumber",
                schema: "governance",
                table: "correspondence",
                columns: new[] { "ChurchId", "ReferenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_meeting_decisions_ChurchId_BoardMeetingId_Sequence",
                schema: "governance",
                table: "meeting_decisions",
                columns: new[] { "ChurchId", "BoardMeetingId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_meeting_decisions_ChurchId_Code",
                schema: "governance",
                table: "meeting_decisions",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_policies_ChurchId_Code",
                schema: "governance",
                table: "policies",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_policies_ChurchId_SupersedesPolicyId",
                schema: "governance",
                table: "policies",
                columns: new[] { "ChurchId", "SupersedesPolicyId" });

            migrationBuilder.CreateIndex(
                name: "IX_records_ChurchId_Code",
                schema: "governance",
                table: "records",
                columns: new[] { "ChurchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_records_ChurchId_IsRestricted",
                schema: "governance",
                table: "records",
                columns: new[] { "ChurchId", "IsRestricted" });

            migrationBuilder.CreateIndex(
                name: "IX_records_ChurchId_RecordDate",
                schema: "governance",
                table: "records",
                columns: new[] { "ChurchId", "RecordDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_records",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "correspondence",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "meeting_decisions",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "records",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "policies",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "board_meetings",
                schema: "governance");
        }
    }
}
