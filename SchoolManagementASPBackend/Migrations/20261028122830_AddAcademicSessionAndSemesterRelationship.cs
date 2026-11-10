using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicSessionAndSemesterRelationship : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create the AcademicSessions table first.
            migrationBuilder.CreateTable(
                name: "AcademicSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(
                        type: "nvarchar(9)",
                        maxLength: 9,
                        nullable: false),
                    StartDate = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: false),
                    EndDate = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicSessions", x => x.Id);
                });

            // 2. Seed the academic session required by the existing semester.
            migrationBuilder.Sql(
                """
        INSERT INTO dbo.AcademicSessions (Name, StartDate, EndDate)
        VALUES (
            N'2026/2027',
            '2026-09-01T00:00:00',
            '2027-08-31T00:00:00'
        );
        """);

            // 3. Add the new FK column as nullable temporarily.
            migrationBuilder.AddColumn<int>(
                name: "AcademicSessionId",
                table: "Semesters",
                type: "int",
                nullable: true);

            // 4. Associate the existing semester with its academic session.
            migrationBuilder.Sql(
                """
        UPDATE dbo.Semesters
        SET AcademicSessionId = (
            SELECT Id
            FROM dbo.AcademicSessions
            WHERE Name = N'2026/2027'
        )
        WHERE Id = 1;
        """);

            // 5. Make the FK column required after backfilling the data.
            migrationBuilder.AlterColumn<int>(
                name: "AcademicSessionId",
                table: "Semesters",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 6. Create the indexes.
            migrationBuilder.CreateIndex(
                name: "IX_Semesters_AcademicSessionId",
                table: "Semesters",
                column: "AcademicSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Code",
                table: "Departments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademicSessions_Name",
                table: "AcademicSessions",
                column: "Name",
                unique: true);

            // 7. Add the foreign key.
            migrationBuilder.AddForeignKey(
                name: "FK_Semesters_AcademicSessions_AcademicSessionId",
                table: "Semesters",
                column: "AcademicSessionId",
                principalTable: "AcademicSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Semesters_AcademicSessions_AcademicSessionId",
                table: "Semesters");

            migrationBuilder.DropTable(
                name: "AcademicSessions");

            migrationBuilder.DropIndex(
                name: "IX_Semesters_AcademicSessionId",
                table: "Semesters");

            migrationBuilder.DropIndex(
                name: "IX_Departments_Code",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "AcademicSessionId",
                table: "Semesters");
        }
    }
}
