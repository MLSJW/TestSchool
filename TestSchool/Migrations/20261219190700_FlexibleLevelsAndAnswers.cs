using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestSchool.Migrations
{
        public partial class FlexibleLevelsAndAnswers : Migration
    {
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AllowedLevels",
                table: "TestAssignments",
                type: "integer",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.Sql("""
                UPDATE "TestAssignments"
                SET "AllowedLevels" = CASE "AllowedDifficulty" WHEN 0 THEN 1 WHEN 1 THEN 2 WHEN 2 THEN 4 ELSE 7 END;
                """);

            migrationBuilder.DropColumn(
                name: "AllowedDifficulty",
                table: "TestAssignments");

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                table: "TaskItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePathSnapshot",
                table: "AttemptTaskOptions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAnswerRevealed",
                table: "AttemptTaskOptions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevisedAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: true);

            
            migrationBuilder.Sql("""
                UPDATE "AttemptTaskOptions" SET "IsAnswerRevealed" = TRUE WHERE "SubmittedAt" IS NOT NULL;
                UPDATE "AttemptTaskOptions" AS option
                SET "Status" = 0
                FROM "TestAttempts" AS attempt
                WHERE option."AttemptId" = attempt."Id" AND attempt."Status" = 0
                    AND option."Status" = 4 AND option."StartedAt" IS NULL AND option."TaskItemId" IS NOT NULL;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TestAssignments_AllowedLevels",
                table: "TestAssignments",
                sql: "\"AllowedLevels\" BETWEEN 1 AND 7");
        }

                protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TestAssignments_AllowedLevels",
                table: "TestAssignments");

            migrationBuilder.AddColumn<int>(
                name: "AllowedDifficulty",
                table: "TestAssignments",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "TestAssignments"
                SET "AllowedDifficulty" = CASE
                    WHEN "AllowedLevels" = 7 THEN NULL
                    WHEN ("AllowedLevels" & 1) <> 0 THEN 0
                    WHEN ("AllowedLevels" & 2) <> 0 THEN 1
                    ELSE 2 END;
                """);

            migrationBuilder.DropColumn(name: "AllowedLevels", table: "TestAssignments");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "ImagePathSnapshot",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "IsAnswerRevealed",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "RevisedAt",
                table: "AttemptTaskOptions");

        }
    }
}
