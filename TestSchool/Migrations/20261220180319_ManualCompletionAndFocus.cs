using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestSchool.Migrations
{
        public partial class ManualCompletionAndFocus : Migration
    {
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            
            migrationBuilder.Sql("""
                UPDATE "AttemptTaskOptions" AS option
                SET "IsAnswerRevealed" = TRUE
                FROM "TestAttempts" AS attempt
                WHERE option."AttemptId" = attempt."Id"
                    AND ((attempt."Status" <> 0 AND option."StartedAt" IS NOT NULL AND option."SubmittedAt" IS NULL)
                         OR (attempt."Status" = 3 AND option."SubmittedAt" IS NOT NULL));
                """);

            migrationBuilder.DropIndex(
                name: "IX_Violations_AttemptId",
                table: "Violations");

            migrationBuilder.AddColumn<Guid>(
                name: "FocusEventId",
                table: "Violations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FocusRound",
                table: "Violations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FocusRound",
                table: "TestAttempts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Violations_AttemptId_FocusRound_FocusEventId",
                table: "Violations",
                columns: new[] { "AttemptId", "FocusRound", "FocusEventId" },
                unique: true);
        }

                protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Violations_AttemptId_FocusRound_FocusEventId",
                table: "Violations");

            migrationBuilder.DropColumn(
                name: "FocusEventId",
                table: "Violations");

            migrationBuilder.DropColumn(
                name: "FocusRound",
                table: "Violations");

            migrationBuilder.DropColumn(
                name: "FocusRound",
                table: "TestAttempts");

            migrationBuilder.CreateIndex(
                name: "IX_Violations_AttemptId",
                table: "Violations",
                column: "AttemptId");
        }
    }
}
