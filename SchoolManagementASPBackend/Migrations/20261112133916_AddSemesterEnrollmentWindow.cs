using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddSemesterEnrollmentWindow : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Semesters_AcademicSessionId",
                table: "Semesters");

            migrationBuilder.DropIndex(
                name: "IX_Semesters_Name",
                table: "Semesters");

            // Step 1: Add nullable columns
            migrationBuilder.AddColumn<DateTime>(
                name: "EnrollmentStartDate",
                table: "Semesters",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EnrollmentEndDate",
                table: "Semesters",
                type: "datetime2",
                nullable: true);

            // Step 2: Backfill existing semesters
            migrationBuilder.Sql("""
        UPDATE Semesters
        SET
            EnrollmentStartDate = StartDate,
            EnrollmentEndDate = EndDate
        WHERE EnrollmentStartDate IS NULL
           OR EnrollmentEndDate IS NULL;
        """);

            // Step 3: Make columns required
            migrationBuilder.AlterColumn<DateTime>(
                name: "EnrollmentStartDate",
                table: "Semesters",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EnrollmentEndDate",
                table: "Semesters",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            // Step 4: Enforce uniqueness within academic sessions
            migrationBuilder.CreateIndex(
                name: "IX_Semesters_AcademicSessionId_Name",
                table: "Semesters",
                columns: new[] { "AcademicSessionId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Semesters_AcademicSessionId_Name",
                table: "Semesters");

            migrationBuilder.DropColumn(
                name: "EnrollmentEndDate",
                table: "Semesters");

            migrationBuilder.DropColumn(
                name: "EnrollmentStartDate",
                table: "Semesters");

            migrationBuilder.CreateIndex(
                name: "IX_Semesters_AcademicSessionId",
                table: "Semesters",
                column: "AcademicSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Semesters_Name",
                table: "Semesters",
                column: "Name",
                unique: true);
        }
    }
}
