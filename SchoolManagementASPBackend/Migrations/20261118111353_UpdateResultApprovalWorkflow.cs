using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateResultApprovalWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAtUtc",
                table: "Results",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Results",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAtUtc",
                table: "Results",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReviewedByUserId",
                table: "Results",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Results",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAtUtc",
                table: "Results",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Enrollments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Enrolled",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateIndex(
                name: "IX_Results_ReviewedByUserId",
                table: "Results",
                column: "ReviewedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Results_GradePoint",
                table: "Results",
                sql: "[GradePoint] >= 0 AND [GradePoint] <= 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Results_Score",
                table: "Results",
                sql: "[Score] >= 0 AND [Score] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Results_Status",
                table: "Results",
                sql: "[Status] IN ('Draft', 'Submitted', 'Published', 'Rejected')");

            migrationBuilder.AddForeignKey(
                name: "FK_Results_Users_ReviewedByUserId",
                table: "Results",
                column: "ReviewedByUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Results_Users_ReviewedByUserId",
                table: "Results");

            migrationBuilder.DropIndex(
                name: "IX_Results_ReviewedByUserId",
                table: "Results");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Results_GradePoint",
                table: "Results");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Results_Score",
                table: "Results");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Results_Status",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "ReviewedAtUtc",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "SubmittedAtUtc",
                table: "Results");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Enrollments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldDefaultValue: "Enrolled");
        }
    }
}
