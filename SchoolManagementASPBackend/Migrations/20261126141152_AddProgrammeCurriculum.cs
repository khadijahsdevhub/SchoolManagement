using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddProgrammeCurriculum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Curricula",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Curricula", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Curricula_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalTable: "Programmes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumCourses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: true),
                    StudyYear = table.Column<int>(type: "int", nullable: true),
                    SemesterPosition = table.Column<int>(type: "int", nullable: false),
                    Classification = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumCourses", x => x.Id);
                    table.CheckConstraint("CK_CurriculumCourses_Classification", "[Classification] IN ('Compulsory', 'Elective')");
                    table.CheckConstraint("CK_CurriculumCourses_LevelOrStudyYear", "([Level] IS NOT NULL AND [Level] IN (100, 200, 300, 400, 500, 600) AND [StudyYear] IS NULL) OR ([Level] IS NULL AND [StudyYear] IS NOT NULL AND [StudyYear] > 0)");
                    table.CheckConstraint("CK_CurriculumCourses_SemesterPosition", "[SemesterPosition] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_CurriculumCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumCourses_Curricula_CurriculumId",
                        column: x => x.CurriculumId,
                        principalTable: "Curricula",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumStudySlots",
                columns: table => new
                {
                    CurriculumId = table.Column<int>(type: "int", nullable: false),
                    StudyYear = table.Column<int>(type: "int", nullable: false),
                    SemesterPosition = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumStudySlots", x => new { x.CurriculumId, x.StudyYear, x.SemesterPosition });
                    table.CheckConstraint("CK_CurriculumStudySlots_ValidSlot", "[StudyYear] > 0 AND [SemesterPosition] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_CurriculumStudySlots_Curricula_CurriculumId",
                        column: x => x.CurriculumId,
                        principalTable: "Curricula",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Curricula_ProgrammeId",
                table: "Curricula",
                column: "ProgrammeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourses_CourseId",
                table: "CurriculumCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourses_CurriculumId_CourseId",
                table: "CurriculumCourses",
                columns: new[] { "CurriculumId", "CourseId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CurriculumCourses");

            migrationBuilder.DropTable(
                name: "CurriculumStudySlots");

            migrationBuilder.DropTable(
                name: "Curricula");
        }
    }
}
