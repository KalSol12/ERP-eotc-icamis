using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EotcIcamis.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class NumberSequenceFiscalPeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_number_sequences_ChurchId_DocumentType_FiscalYear",
                schema: "platform",
                table: "number_sequences");

            migrationBuilder.DropColumn(
                name: "FiscalYear",
                schema: "platform",
                table: "number_sequences");

            migrationBuilder.AddColumn<Guid>(
                name: "FiscalPeriodId",
                schema: "platform",
                table: "number_sequences",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_number_sequences_ChurchId_DocumentType_FiscalPeriodId",
                schema: "platform",
                table: "number_sequences",
                columns: new[] { "ChurchId", "DocumentType", "FiscalPeriodId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_number_sequences_ChurchId_DocumentType_FiscalPeriodId",
                schema: "platform",
                table: "number_sequences");

            migrationBuilder.DropColumn(
                name: "FiscalPeriodId",
                schema: "platform",
                table: "number_sequences");

            migrationBuilder.AddColumn<string>(
                name: "FiscalYear",
                schema: "platform",
                table: "number_sequences",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_number_sequences_ChurchId_DocumentType_FiscalYear",
                schema: "platform",
                table: "number_sequences",
                columns: new[] { "ChurchId", "DocumentType", "FiscalYear" },
                unique: true);
        }
    }
}
