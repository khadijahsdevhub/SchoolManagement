using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementASPBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceRegisters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Attendances",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "AttendanceRosterCutovers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CaptureFloorUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRosterCutovers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceSaveReceipts",
                columns: table => new
                {
                    ClassSessionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceSaveReceipts", x => new { x.ClassSessionId, x.UserId, x.Key });
                    table.ForeignKey(
                        name: "FK_AttendanceSaveReceipts_ClassSessions_ClassSessionId",
                        column: x => x.ClassSessionId,
                        principalTable: "ClassSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentEligibilityPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    CourseOfferingId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentEligibilityPeriods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SessionAttendanceRosters",
                columns: table => new
                {
                    ClassSessionId = table.Column<int>(type: "int", nullable: false),
                    EligibilityInstantUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAttendanceRosters", x => x.ClassSessionId);
                    table.ForeignKey(
                        name: "FK_SessionAttendanceRosters_ClassSessions_ClassSessionId",
                        column: x => x.ClassSessionId,
                        principalTable: "ClassSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionAttendanceMembers",
                columns: table => new
                {
                    ClassSessionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAttendanceMembers", x => new { x.ClassSessionId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_SessionAttendanceMembers_SessionAttendanceRosters_ClassSessionId",
                        column: x => x.ClassSessionId,
                        principalTable: "SessionAttendanceRosters",
                        principalColumn: "ClassSessionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SessionAttendanceMembers_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentEligibilityPeriods_CourseOfferingId_EffectiveFromUtc_EffectiveToUtc",
                table: "EnrollmentEligibilityPeriods",
                columns: new[] { "CourseOfferingId", "EffectiveFromUtc", "EffectiveToUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentEligibilityPeriods_CourseOfferingId_StudentId",
                table: "EnrollmentEligibilityPeriods",
                columns: new[] { "CourseOfferingId", "StudentId" },
                unique: true,
                filter: "[EffectiveToUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendanceMembers_StudentId",
                table: "SessionAttendanceMembers",
                column: "StudentId");

            // The table lock is held until the migration transaction commits with the trigger installed.
            migrationBuilder.Sql("""
                DECLARE @lockedRows bigint;
                SELECT @lockedRows = COUNT_BIG(*) FROM [Enrollments] WITH (TABLOCKX, HOLDLOCK);
                DECLARE @cutover datetime2 = SYSUTCDATETIME();
                INSERT INTO [AttendanceRosterCutovers] ([Id], [EffectiveFromUtc], [CaptureFloorUtc])
                VALUES (1, @cutover, @cutover);
                INSERT INTO [EnrollmentEligibilityPeriods] ([StudentId], [CourseOfferingId], [EffectiveFromUtc])
                SELECT [StudentId], [CourseOfferingId], @cutover FROM [Enrollments] WHERE UPPER([Status]) = N'ENROLLED';
                """);

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER [TR_Enrollments_AttendanceEligibility] ON [Enrollments]
                AFTER INSERT, UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock @Resource = ''SchoolMS:Attendance:Eligibility'',
                        @LockMode = ''Exclusive'', @LockOwner = ''Transaction'', @LockTimeout = 10000;
                    IF @result < 0 THROW 51000, ''Could not capture enrollment eligibility.'', 1;

                    DECLARE @effective datetime2 = SYSUTCDATETIME();
                    DECLARE @floor datetime2;
                    SELECT @floor = [CaptureFloorUtc] FROM [AttendanceRosterCutovers] WHERE [Id] = 1;
                    IF @effective < @floor SET @effective = @floor;
                    UPDATE [AttendanceRosterCutovers] SET [CaptureFloorUtc] = @effective WHERE [Id] = 1;

                    WITH Ended AS (
                        SELECT [StudentId], [CourseOfferingId] FROM deleted WHERE UPPER([Status]) = N''ENROLLED''
                        EXCEPT
                        SELECT [StudentId], [CourseOfferingId] FROM inserted WHERE UPPER([Status]) = N''ENROLLED''
                    )
                    UPDATE period SET [EffectiveToUtc] = @effective
                    FROM [EnrollmentEligibilityPeriods] AS period
                    INNER JOIN Ended ON Ended.[StudentId] = period.[StudentId]
                        AND Ended.[CourseOfferingId] = period.[CourseOfferingId]
                    WHERE period.[EffectiveToUtc] IS NULL;

                    WITH Started AS (
                        SELECT [StudentId], [CourseOfferingId] FROM inserted WHERE UPPER([Status]) = N''ENROLLED''
                        EXCEPT
                        SELECT [StudentId], [CourseOfferingId] FROM deleted WHERE UPPER([Status]) = N''ENROLLED''
                    )
                    INSERT INTO [EnrollmentEligibilityPeriods] ([StudentId], [CourseOfferingId], [EffectiveFromUtc])
                    SELECT [StudentId], [CourseOfferingId], @effective FROM Started;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [TR_Enrollments_AttendanceEligibility];");

            migrationBuilder.DropTable(
                name: "AttendanceRosterCutovers");

            migrationBuilder.DropTable(
                name: "AttendanceSaveReceipts");

            migrationBuilder.DropTable(
                name: "EnrollmentEligibilityPeriods");

            migrationBuilder.DropTable(
                name: "SessionAttendanceMembers");

            migrationBuilder.DropTable(
                name: "SessionAttendanceRosters");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Attendances");
        }
    }
}
