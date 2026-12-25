using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestSchool.Migrations
{
        public partial class SchoolWorkflow : Migration
    {
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TestAttempts_TestAssignmentId",
                table: "TestAttempts");

            migrationBuilder.DropIndex(
                name: "IX_TestAssignments_TestId",
                table: "TestAssignments");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleSessions_TestId",
                table: "PuzzleSessions");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleAwards_PuzzlePieceId",
                table: "PuzzleAwards");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleAwards_TestAttemptedId",
                table: "PuzzleAwards");

            migrationBuilder.AddColumn<long>(
                name: "TeacherId",
                table: "Topics",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TopicId",
                table: "TestTasks",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TeacherId",
                table: "Tests",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AllowedDifficulty",
                table: "TestAssignments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "StudentId",
                table: "TestAssignments",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TeacherId",
                table: "Puzzles",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "SubmittedAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "DeadlineAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<string>(
                name: "AnswerSnapshot",
                table: "AttemptTaskOptions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConditionSnapshot",
                table: "AttemptTaskOptions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Difficulty",
                table: "AttemptTaskOptions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "TaskItemId",
                table: "AttemptTaskOptions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TeacherId",
                table: "AspNetUsers",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Topics_TeacherId",
                table: "Topics",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_TestTasks_TopicId",
                table: "TestTasks",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_Tests_TeacherId",
                table: "Tests",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_TestAttempts_Status_OverallDeadlineAt",
                table: "TestAttempts",
                columns: new[] { "Status", "OverallDeadlineAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TestAttempts_TestAssignmentId",
                table: "TestAttempts",
                column: "TestAssignmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TestAssignments_StudentId",
                table: "TestAssignments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_TestAssignments_TestId_StudentId",
                table: "TestAssignments",
                columns: new[] { "TestId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleSessions_TestId",
                table: "PuzzleSessions",
                column: "TestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Puzzles_TeacherId",
                table: "Puzzles",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleAwards_PuzzlePieceId",
                table: "PuzzleAwards",
                column: "PuzzlePieceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleAwards_TestAttemptedId",
                table: "PuzzleAwards",
                column: "TestAttemptedId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttemptTaskOptions_AttemptId",
                table: "AttemptTaskOptions",
                column: "AttemptId",
                unique: true,
                filter: "\"Status\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptTaskOptions_AttemptId_TaskItemId",
                table: "AttemptTaskOptions",
                columns: new[] { "AttemptId", "TaskItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttemptTaskOptions_AttemptId_TestTaskId_Difficulty",
                table: "AttemptTaskOptions",
                columns: new[] { "AttemptId", "TestTaskId", "Difficulty" },
                unique: true,
                filter: "\"TaskItemId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptTaskOptions_Status_DeadlineAt",
                table: "AttemptTaskOptions",
                columns: new[] { "Status", "DeadlineAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AttemptTaskOptions_TaskItemId",
                table: "AttemptTaskOptions",
                column: "TaskItemId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TeacherId",
                table: "AspNetUsers",
                column: "TeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_TeacherId",
                table: "AspNetUsers",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttemptTaskOptions_TaskItems_TaskItemId",
                table: "AttemptTaskOptions",
                column: "TaskItemId",
                principalTable: "TaskItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Puzzles_AspNetUsers_TeacherId",
                table: "Puzzles",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TestAssignments_AspNetUsers_StudentId",
                table: "TestAssignments",
                column: "StudentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tests_AspNetUsers_TeacherId",
                table: "Tests",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TestTasks_Topics_TopicId",
                table: "TestTasks",
                column: "TopicId",
                principalTable: "Topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Topics_AspNetUsers_TeacherId",
                table: "Topics",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

                protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_TeacherId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_AttemptTaskOptions_TaskItems_TaskItemId",
                table: "AttemptTaskOptions");

            migrationBuilder.DropForeignKey(
                name: "FK_Puzzles_AspNetUsers_TeacherId",
                table: "Puzzles");

            migrationBuilder.DropForeignKey(
                name: "FK_TestAssignments_AspNetUsers_StudentId",
                table: "TestAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Tests_AspNetUsers_TeacherId",
                table: "Tests");

            migrationBuilder.DropForeignKey(
                name: "FK_TestTasks_Topics_TopicId",
                table: "TestTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_Topics_AspNetUsers_TeacherId",
                table: "Topics");

            migrationBuilder.DropIndex(
                name: "IX_Topics_TeacherId",
                table: "Topics");

            migrationBuilder.DropIndex(
                name: "IX_TestTasks_TopicId",
                table: "TestTasks");

            migrationBuilder.DropIndex(
                name: "IX_Tests_TeacherId",
                table: "Tests");

            migrationBuilder.DropIndex(
                name: "IX_TestAttempts_Status_OverallDeadlineAt",
                table: "TestAttempts");

            migrationBuilder.DropIndex(
                name: "IX_TestAttempts_TestAssignmentId",
                table: "TestAttempts");

            migrationBuilder.DropIndex(
                name: "IX_TestAssignments_StudentId",
                table: "TestAssignments");

            migrationBuilder.DropIndex(
                name: "IX_TestAssignments_TestId_StudentId",
                table: "TestAssignments");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleSessions_TestId",
                table: "PuzzleSessions");

            migrationBuilder.DropIndex(
                name: "IX_Puzzles_TeacherId",
                table: "Puzzles");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleAwards_PuzzlePieceId",
                table: "PuzzleAwards");

            migrationBuilder.DropIndex(
                name: "IX_PuzzleAwards_TestAttemptedId",
                table: "PuzzleAwards");

            migrationBuilder.DropIndex(
                name: "IX_AttemptTaskOptions_AttemptId",
                table: "AttemptTaskOptions");

            migrationBuilder.DropIndex(
                name: "IX_AttemptTaskOptions_AttemptId_TaskItemId",
                table: "AttemptTaskOptions");

            migrationBuilder.DropIndex(
                name: "IX_AttemptTaskOptions_AttemptId_TestTaskId_Difficulty",
                table: "AttemptTaskOptions");

            migrationBuilder.DropIndex(
                name: "IX_AttemptTaskOptions_Status_DeadlineAt",
                table: "AttemptTaskOptions");

            migrationBuilder.DropIndex(
                name: "IX_AttemptTaskOptions_TaskItemId",
                table: "AttemptTaskOptions");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_TeacherId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "TopicId",
                table: "TestTasks");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Tests");

            migrationBuilder.DropColumn(
                name: "AllowedDifficulty",
                table: "TestAssignments");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "TestAssignments");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Puzzles");

            migrationBuilder.DropColumn(
                name: "AnswerSnapshot",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "ConditionSnapshot",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "Difficulty",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "TaskItemId",
                table: "AttemptTaskOptions");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "SubmittedAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "DeadlineAt",
                table: "AttemptTaskOptions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TestAttempts_TestAssignmentId",
                table: "TestAttempts",
                column: "TestAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TestAssignments_TestId",
                table: "TestAssignments",
                column: "TestId");

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleSessions_TestId",
                table: "PuzzleSessions",
                column: "TestId");

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleAwards_PuzzlePieceId",
                table: "PuzzleAwards",
                column: "PuzzlePieceId");

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleAwards_TestAttemptedId",
                table: "PuzzleAwards",
                column: "TestAttemptedId");
        }
    }
}
