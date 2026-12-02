using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduledSemesterPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SemesterPosition",
                table: "Semesters",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                WITH CanonicalSemesters AS (
                    SELECT [Id], [AcademicSessionId],
                           CASE UPPER(TRIM([Name]) COLLATE Latin1_General_100_BIN2)
                               WHEN N'FIRST SEMESTER' THEN 1
                               WHEN N'SECOND SEMESTER' THEN 2
                           END AS [Position]
                    FROM [Semesters]
                ),
                UnambiguousSemesters AS (
                    SELECT [Id], [Position],
                           COUNT(*) OVER (PARTITION BY [AcademicSessionId], [Position]) AS [Matches]
                    FROM CanonicalSemesters
                    WHERE [Position] IS NOT NULL
                )
                UPDATE semester
                SET [SemesterPosition] = canonical.[Position]
                FROM [Semesters] AS semester
                INNER JOIN UnambiguousSemesters AS canonical ON canonical.[Id] = semester.[Id]
                WHERE canonical.[Matches] = 1;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Semesters_SemesterPosition",
                table: "Semesters",
                sql: "[SemesterPosition] IS NULL OR [SemesterPosition] IN (1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Semesters_SemesterPosition",
                table: "Semesters");

            migrationBuilder.DropColumn(
                name: "SemesterPosition",
                table: "Semesters");
        }
    }
}
