using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.DTOs.ClassSessions;
using SchoolManagementASPBackend.Repositories.ClassSessions;
using SchoolManagementASPBackend.Services.Users;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Tests;

public sealed class AttendanceRegisterSqlServerTests
{
    private const string ConnectionVariable = "SCHOOLMS_TEST_SQLSERVER";
    private const string Password = "Attendance-test-password-42";

    [SqlServerFact]
    public async Task MigratedRosterAndAtomicSaveFollowSessionTimeAndPreserveHistoricalMarks()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            InitialCatalog = $"SchoolManagementAttendanceTest_{Guid.NewGuid():N}"
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:SchoolDatabase"] = connection.ConnectionString }));
        });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        Assert.Equal(connection.InitialCatalog, db.Database.GetDbConnection().Database);
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261201181357_AddScheduledSemesterPosition");

            var now = DateTime.UtcNow;
            var schoolAdmin = new Role { Name = "SchoolAdmin" };
            var teacherRole = new Role { Name = "Teacher" };
            var studentRole = new Role { Name = "Student" };
            var passwordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().HashPassword(Password);
            User User(string email, Role role) => new()
            {
                Email = email, FirstName = "Ada", LastName = "Okafor", PasswordHash = passwordHash,
                UserRoles = [new UserRole { Role = role }]
            };

            var adminUser = User("admin@example.invalid", schoolAdmin);
            var teacherUser = User("teacher@example.invalid", teacherRole);
            var otherTeacher = User("unassigned@example.invalid", teacherRole);
            var department = new Department
            {
                Name = "Computing", Code = "CMP", Faculty = new Faculty { Name = "Science", Code = "SCI" }
            };
            var programme = new Programme
            {
                Name = "Computer Science", Code = "CS", Department = department, StudyType = "Undergraduate",
                DegreeType = "B.Sc.", DurationInYears = 4
            };
            Student Student(string label) => new()
            {
                Programme = programme, MatricNumber = $"CS/{label}", Level = 100, AdmissionYear = now.Year,
                User = User($"{label}@example.invalid", studentRole)
            };
            var baseline = Student("baseline");
            var dropping = Student("dropping");
            var late = Student("late");
            var outside = Student("outside");
            var semester = new Semester
            {
                Name = "First Semester", StartDate = now.AddDays(-30), EndDate = now.AddDays(30),
                EnrollmentStartDate = now.AddDays(-2), EnrollmentEndDate = now.AddDays(2),
                AcademicSession = new AcademicSession
                {
                    Name = "2090/2091", StartDate = now.AddDays(-30), EndDate = now.AddDays(30)
                }
            };
            var teacher = new Teacher { User = teacherUser, Department = department };
            CourseOffering Offering(string code) => new()
            {
                Teacher = teacher, Semester = semester,
                Course = new Course { Department = department, Code = code, Name = "Computing", CreditUnits = 3 }
            };
            var offering = Offering("CSC101");
            var emptyOffering = Offering("CSC102");
            emptyOffering.Teacher = new Teacher { User = otherTeacher, Department = department };
            var otherOffering = Offering("CSC103");
            otherOffering.Teacher = emptyOffering.Teacher;
            ClassSession Session(CourseOffering course, DateTime start) => new()
            {
                CourseOffering = course, StartTime = start, EndTime = start.AddMinutes(30),
                Topic = "Data structures", Description = "Lecture"
            };
            Enrollment Enrollment(Student student) => new()
            {
                Student = student, CourseOffering = offering, Status = "Enrolled", EnrollmentDate = now.AddDays(-1)
            };
            var baselineEnrollment = Enrollment(baseline);
            baselineEnrollment.Status = "Dropped";
            var droppingEnrollment = Enrollment(dropping);
            var historic = Session(offering, now.AddDays(-1));
            db.AddRange(adminUser, baselineEnrollment, droppingEnrollment, late, outside, emptyOffering, otherOffering, historic);
            await db.SaveChangesAsync();
            // The older schema has no rowversion column yet.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [Attendances] ([StudentId], [ClassSessionId], [Status])
                VALUES ({outside.Id}, {historic.Id}, N'Present');
                """);
            using (var writerScope = factory.Services.CreateScope())
            {
                var writer = writerScope.ServiceProvider.GetRequiredService<SchoolDbContext>();
                await using var transaction = await writer.Database.BeginTransactionAsync();
                await writer.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE [Enrollments] SET [Status] = N'Enrolled' WHERE [Id] = {baselineEnrollment.Id};
                    """);
                var applyingCutover = migrator.MigrateAsync();
                await Task.Delay(50);
                Assert.False(applyingCutover.IsCompleted);
                await transaction.CommitAsync();
                await applyingCutover;
            }

            var history = db.Set<EnrollmentEligibilityPeriod>().AsNoTracking();
            var started = await history.OrderBy(row => row.Id).ToArrayAsync();
            var cutover = DateTime.SpecifyKind((await db.Set<AttendanceRosterCutover>().AsNoTracking().SingleAsync()).EffectiveFromUtc,
                DateTimeKind.Utc);
            Assert.Equal(2, started.Length);
            Assert.All(started, period => Assert.Equal(cutover, period.EffectiveFromUtc));
            await using (var transaction = await db.Database.BeginTransactionAsync())
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE [Enrollments] SET [Status] = N'Completed' WHERE [Id] = {baselineEnrollment.Id};
                    """);
                Assert.NotNull((await history.SingleAsync(period => period.StudentId == baseline.Id)).EffectiveToUtc);
                await transaction.RollbackAsync();
            }
            Assert.Null((await history.SingleAsync(period => period.StudentId == baseline.Id)).EffectiveToUtc);

            using var admin = await LoginAsync(factory, adminUser.Email);
            using var assigned = await LoginAsync(factory, teacherUser.Email);
            using var unassigned = await LoginAsync(factory, otherTeacher.Email);
            using var student = await LoginAsync(factory, dropping.User.Email);
            using var lateStudent = await LoginAsync(factory, late.User.Email);
            using var anonymous = factory.CreateClient();

            await Task.Delay(25);
            (await student.PatchAsync($"/api/Enrollments/{droppingEnrollment.Id}/drop", null)).EnsureSuccessStatusCode();
            var drop = (await history.SingleAsync(period => period.StudentId == dropping.Id)).EffectiveToUtc!.Value;
            Assert.True(drop > cutover);

            await Task.Delay(25);
            (await student.PostAsJsonAsync("/api/Enrollments", new { courseOfferingId = offering.Id })).EnsureSuccessStatusCode();
            var reactivation = await history.SingleAsync(period => period.StudentId == dropping.Id && period.EffectiveToUtc == null);
            Assert.True(reactivation.EffectiveFromUtc > drop);
            var original = await db.Enrollments.AsNoTracking().SingleAsync(row => row.Id == droppingEnrollment.Id);
            Assert.Equal(droppingEnrollment.EnrollmentDate, original.EnrollmentDate);

            await Task.Delay(25);
            (await lateStudent.PostAsJsonAsync("/api/Enrollments", new { courseOfferingId = offering.Id })).EnsureSuccessStatusCode();
            var lateStart = (await history.SingleAsync(period => period.StudentId == late.Id)).EffectiveFromUtc;

            var boundary = Session(offering, cutover);
            var gap = Session(offering, DateTime.SpecifyKind(drop, DateTimeKind.Utc));
            var resumed = Session(offering, DateTime.SpecifyKind(reactivation.EffectiveFromUtc, DateTimeKind.Utc));
            var lateBoundary = Session(offering, DateTime.SpecifyKind(lateStart, DateTimeKind.Utc));
            var empty = Session(emptyOffering, cutover);
            var upcoming = Session(offering, now.AddDays(1));
            db.AddRange(boundary, gap, resumed, lateBoundary, empty, upcoming);
            db.Attendances.Add(new Attendance { Student = outside, ClassSession = boundary, Status = "Absent" });
            await db.SaveChangesAsync();

            const string directoryPath = "/api/Attendances/sessions";
            const string overviewPath = "/api/Attendances/overview";
            var offeringScope = $"semesterId={semester.Id}&courseOfferingId={offering.Id}";
            foreach (var path in new[] { directoryPath, overviewPath })
            {
                Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, (await assigned.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(path + "?semesterId=0")).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(path + "?from=2026-01-01")).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(path +
                    "?from=2026-01-02T00:00:00Z&to=2026-01-01T00:00:00Z")).StatusCode);
            }
            foreach (var query in new[] { "coverage=", "coverage=0", "coverage=invalid", "sortBy=invalid", "pageSize=101" })
                Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(directoryPath + "?" + query)).StatusCode);

            var initialDirectory = await ReadAsync(admin, directoryPath + "?" + offeringScope);
            var initialOverview = await ReadAsync(admin, overviewPath + "?" + offeringScope);
            Assert.Empty(await db.Set<SessionAttendanceRoster>().ToListAsync());
            Assert.Empty(await db.Set<SessionAttendanceMember>().ToListAsync());
            Assert.Equal(6, initialDirectory.GetProperty("totalCount").GetInt32());
            var unopened = SessionRow(initialDirectory.GetProperty("sessions"), boundary.Id);
            Assert.Equal("Unmarked", unopened.GetProperty("coverage").GetString());
            Assert.Equal(2, unopened.GetProperty("expectedCount").GetInt32());
            Assert.Equal(1, unopened.GetProperty("recordedCount").GetInt32());
            Assert.Equal(0, unopened.GetProperty("markedCount").GetInt32());
            Assert.Equal("UnknownRoster", SessionRow(initialDirectory.GetProperty("sessions"), historic.Id)
                .GetProperty("coverage").GetString());
            var upcomingSummary = SessionRow(initialDirectory.GetProperty("sessions"), upcoming.Id);
            Assert.Equal("Upcoming", upcomingSummary.GetProperty("coverage").GetString());
            Assert.Equal(JsonValueKind.Null, upcomingSummary.GetProperty("expectedCount").ValueKind);
            Assert.Equal(8, Count(initialOverview, "verifiedExpectedCount"));
            Assert.Equal(2, Count(initialOverview, "sessionsWithMarks"));
            Assert.Equal(0, initialOverview.GetProperty("markingCoverage").GetDecimal());
            Assert.Equal(JsonValueKind.Null, initialOverview.GetProperty("presentRate").ValueKind);
            Assert.Equal(1, Count(initialOverview, "unknownRosterSessions"));
            Assert.Equal(1, Count(initialOverview, "upcomingSessions"));
            Assert.Equal(0m, initialOverview.GetProperty("markingCoverage").GetDecimal());
            Assert.Equal(JsonValueKind.Null, initialOverview.GetProperty("presentRate").ValueKind);
            Assert.Equal(5, initialOverview.GetProperty("recentSessions").GetArrayLength());
            Assert.True(JsonElement.DeepEquals(unopened, SessionRow(initialOverview.GetProperty("recentSessions"), boundary.Id)));

            var exactStart = Uri.EscapeDataString(cutover.ToString("O"));
            var startWindow = $"from={exactStart}&to={Uri.EscapeDataString(cutover.AddTicks(1).ToString("O"))}";
            var sameTimeScope = $"semesterId={semester.Id}&{startWindow}";
            var ordered = new[] { boundary.Id, empty.Id }.Order().ToArray();
            for (var page = 1; page <= 2; page++)
            {
                var tied = await ReadAsync(admin, $"{directoryPath}?{sameTimeScope}&pageSize=1&page={page}");
                Assert.Equal(2, tied.GetProperty("totalCount").GetInt32());
                Assert.Equal(ordered[page - 1], tied.GetProperty("sessions")[0].GetProperty("id").GetInt32());
            }
            foreach (var descending in new[] { "true", "false" })
            {
                var sorted = await ReadAsync(admin, $"{directoryPath}?{offeringScope}&sortBy=expectedCount&sortDescending={descending}");
                Assert.All(sorted.GetProperty("sessions").EnumerateArray().TakeLast(2),
                    row => Assert.Equal(JsonValueKind.Null, row.GetProperty("expectedCount").ValueKind));
            }
            var edge = await ReadAsync(admin, $"{directoryPath}?courseOfferingId={emptyOffering.Id}" +
                $"&from={Uri.EscapeDataString(empty.EndTime.ToString("O"))}");
            Assert.Equal(0, edge.GetProperty("totalCount").GetInt32());
            var startEdge = await ReadAsync(admin, $"{directoryPath}?courseOfferingId={emptyOffering.Id}&to={exactStart}");
            Assert.Equal(0, startEdge.GetProperty("totalCount").GetInt32());
            var combined = await ReadAsync(admin, $"{directoryPath}?{offeringScope}&{startWindow}" +
                "&coverage=%20unmarked%20&pageSize=1");
            Assert.Equal(boundary.Id, Assert.Single(combined.GetProperty("sessions").EnumerateArray()).GetProperty("id").GetInt32());
            var emptyOverview = await ReadAsync(admin, $"{overviewPath}?courseOfferingId={otherOffering.Id}");
            Assert.All(emptyOverview.GetProperty("totals").EnumerateObject(), field => Assert.Equal(0, field.Value.GetInt64()));
            Assert.Equal(JsonValueKind.Null, emptyOverview.GetProperty("markingCoverage").ValueKind);
            Assert.Equal(JsonValueKind.Null, emptyOverview.GetProperty("presentRate").ValueKind);

            foreach (var (caller, code) in new[]
                { (anonymous, HttpStatusCode.Unauthorized), (student, HttpStatusCode.Forbidden), (unassigned, HttpStatusCode.Forbidden) })
            {
                Assert.Equal(code, (await caller.GetAsync(Register(boundary.Id))).StatusCode);
                Assert.Equal(code, (await SaveAsync(caller, boundary.Id, "blocked", new { marks = new[] { Item(baseline.Id, "Present") } })).StatusCode);
            }
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Register(int.MaxValue))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(Register(0))).StatusCode);

            var unknown = await ReadAsync(assigned, Register(historic.Id));
            Assert.Equal("unknown", unknown.GetProperty("rosterState").GetString());
            Assert.Equal(JsonValueKind.Null, unknown.GetProperty("totals").GetProperty("expectedCount").ValueKind);
            Assert.Equal("unknown", Row(unknown, outside.Id).GetProperty("eligibility").GetString());
            var historicVersion = Version(Row(unknown, outside.Id));
            var historicalCorrection = await SaveAsync(admin, historic.Id, "historical",
                new { marks = new[] { Item(outside.Id, "Late", historicVersion) } });
            Assert.Equal(HttpStatusCode.OK, historicalCorrection.StatusCode);
            var historicalCreate = await SaveAsync(admin, historic.Id, "historical-create",
                new { marks = new[] { Item(baseline.Id, "Present") } });
            await AssertRowErrorAsync(historicalCreate, HttpStatusCode.BadRequest, baseline.Id, "RosterUnknown");

            var verified = await ReadAsync(assigned, Register(boundary.Id));
            Assert.Equal("verified", verified.GetProperty("rosterState").GetString());
            Assert.Equal(cutover, verified.GetProperty("eligibilityInstantUtc").GetDateTime());
            Assert.Equal(2, Count(verified, "expectedCount"));
            Assert.Equal(1, Count(verified, "recordedCount"));
            Assert.Equal(0, Count(verified, "markedCount"));
            Assert.Equal(2, Count(verified, "unmarkedCount"));
            Assert.Equal(1, Count(verified, "outsideRosterMarkedCount"));
            Assert.Equal("outsideRoster", Row(verified, outside.Id).GetProperty("eligibility").GetString());
            Assert.Equal(JsonValueKind.Null, Row(verified, dropping.Id).GetProperty("mark").ValueKind);
            Assert.DoesNotContain(verified.GetProperty("students").EnumerateArray(), row => row.GetProperty("studentId").GetInt32() == late.Id);
            Assert.Equal(1, Count(await ReadAsync(admin, Register(gap.Id)), "expectedCount"));
            Assert.Equal(2, Count(await ReadAsync(admin, Register(resumed.Id)), "expectedCount"));
            Assert.Equal(3, Count(await ReadAsync(admin, Register(lateBoundary.Id)), "expectedCount"));
            var verifiedEmpty = await ReadAsync(admin, Register(empty.Id));
            Assert.Equal("verified", verifiedEmpty.GetProperty("rosterState").GetString());
            Assert.Equal(0, Count(verifiedEmpty, "expectedCount"));
            Assert.Equal("provisional", (await ReadAsync(admin, Register(upcoming.Id))).GetProperty("rosterState").GetString());
            var early = await SaveAsync(admin, upcoming.Id, "early", new { marks = new[] { Item(baseline.Id, "Present") } });
            await AssertRowErrorAsync(early, HttpStatusCode.BadRequest, baseline.Id, "SessionNotStarted");

            var filtered = await ReadAsync(admin, Register(boundary.Id) + "?pageSize=1&page=2&markStatus=Unmarked&searchTerm=aDa%20ok");
            Assert.Equal(2, filtered.GetProperty("totalCount").GetInt32());
            Assert.Equal(Math.Max(baseline.Id, dropping.Id), Assert.Single(filtered.GetProperty("students").EnumerateArray())
                .GetProperty("studentId").GetInt32());
            Assert.Equal(2, Count(filtered, "unmarkedCount"));
            var matric = await ReadAsync(admin, Register(boundary.Id) + "?searchTerm=cs%2Foutside&markStatus=absent");
            Assert.Equal(outside.Id, Assert.Single(matric.GetProperty("students").EnumerateArray()).GetProperty("studentId").GetInt32());

            var outsideVersion = Version(Row(verified, outside.Id));
            var mixed = new { marks = new[] { Item(baseline.Id, " present "), Item(outside.Id, "late", outsideVersion) } };
            var saved = await SaveAsync(assigned, boundary.Id, "mixed", mixed);
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            var savedJson = (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetRawText();
            var updated = await ReadAsync(admin, Register(boundary.Id));
            Assert.Equal(1, Count(updated, "markedCount"));
            Assert.Equal(1, Count(updated, "unmarkedCount"));
            var partial = await ReadAsync(admin, $"{directoryPath}?{offeringScope}&coverage=PartiallyMarked");
            Assert.Equal(boundary.Id, Assert.Single(partial.GetProperty("sessions").EnumerateArray()).GetProperty("id").GetInt32());
            Assert.Equal("Late", Row(updated, outside.Id).GetProperty("mark").GetProperty("status").GetString());
            Assert.NotEqual(outsideVersion, Version(Row(updated, outside.Id)));

            var oldVersion = Version(Row(updated, baseline.Id));
            var markId = Row(updated, baseline.Id).GetProperty("mark").GetProperty("id").GetInt32();
            (await admin.PutAsJsonAsync($"/api/Attendances/{markId}", new { status = "Present" })).EnsureSuccessStatusCode();
            var afterLegacy = await ReadAsync(admin, Register(boundary.Id));
            Assert.NotEqual(oldVersion, Version(Row(afterLegacy, baseline.Id)));
            var replay = await SaveAsync(assigned, boundary.Id, "mixed", mixed);
            Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
            Assert.Equal(savedJson, (await replay.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
            Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(assigned, boundary.Id, "mixed",
                new { marks = new[] { Item(dropping.Id, "Late") } })).StatusCode);

            var stale = await SaveAsync(admin, boundary.Id, "stale", new
            {
                marks = new[] { Item(dropping.Id, "Present"), Item(baseline.Id, "Absent", oldVersion) }
            });
            await AssertRowErrorAsync(stale, HttpStatusCode.Conflict, baseline.Id, "StaleVersion");
            var invalid = await SaveAsync(admin, boundary.Id, "invalid", new
            {
                marks = new[] { Item(dropping.Id, "Present"), Item(late.Id, "Present") }
            });
            await AssertRowErrorAsync(invalid, HttpStatusCode.BadRequest, late.Id, "StudentNotExpected");
            var missingVersion = await SaveAsync(admin, boundary.Id, "missing-version",
                new { marks = new[] { new { studentId = dropping.Id, status = "Present" } } });
            await AssertRowErrorAsync(missingVersion, HttpStatusCode.BadRequest, dropping.Id, "ExpectedVersionRequired");
            var unmarkedStatus = await SaveAsync(admin, boundary.Id, "invalid-status",
                new { marks = new[] { Item(dropping.Id, "Unmarked") } });
            await AssertRowErrorAsync(unmarkedStatus, HttpStatusCode.BadRequest, dropping.Id, "InvalidStatus");
            Assert.Equal(JsonValueKind.Null, Row(await ReadAsync(admin, Register(boundary.Id)), dropping.Id).GetProperty("mark").ValueKind);

            var race = await Task.WhenAll(
                SaveAsync(admin, boundary.Id, "race-one", new { marks = new[] { Item(dropping.Id, "Present") } }),
                SaveAsync(assigned, boundary.Id, "race-two", new { marks = new[] { Item(dropping.Id, "Late") } }));
            Assert.Single(race, response => response.StatusCode == HttpStatusCode.OK);
            await AssertRowErrorAsync(Assert.Single(race, response => response.StatusCode == HttpStatusCode.Conflict),
                HttpStatusCode.Conflict, dropping.Id, "MarkAlreadyExists");
            Assert.Equal(2, Count(await ReadAsync(admin, Register(boundary.Id)), "markedCount"));
            using (var duplicateScope = factory.Services.CreateScope())
            {
                var duplicateDb = duplicateScope.ServiceProvider.GetRequiredService<SchoolDbContext>();
                duplicateDb.Attendances.Add(new Attendance
                {
                    ClassSessionId = boundary.Id, StudentId = dropping.Id, Status = "Absent"
                });
                var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => duplicateDb.SaveChangesAsync());
                Assert.Contains(Assert.IsType<SqlException>(duplicate.InnerException).Number, new[] { 2601, 2627 });
            }

            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE [AttendanceSaveReceipts] ADD CONSTRAINT [CK_TestRejectReceipt] CHECK ([Key] <> N'fail-receipt');
                """);
            var failedReceipt = await SaveAsync(admin, gap.Id, "fail-receipt",
                new { marks = new[] { Item(baseline.Id, "Present") } });
            Assert.Equal(HttpStatusCode.InternalServerError, failedReceipt.StatusCode);
            Assert.Equal(JsonValueKind.Null, Row(await ReadAsync(admin, Register(gap.Id)), baseline.Id).GetProperty("mark").ValueKind);

            var edit = new
            {
                courseOfferingId = emptyOffering.Id, topic = "Edited", description = "Lecture",
                startTime = cutover.AddDays(2), endTime = cutover.AddDays(2).AddMinutes(30)
            };
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/ClassSessions/{empty.Id}", edit)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/ClassSessions/{empty.Id}",
                edit with { courseOfferingId = otherOffering.Id, startTime = cutover, endTime = cutover.AddMinutes(30) })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/ClassSessions/{empty.Id}",
                edit with { startTime = cutover, endTime = cutover.AddMinutes(30) })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/ClassSessions/{empty.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/ClassSessions/{historic.Id}",
                edit with { courseOfferingId = offering.Id })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/ClassSessions/{upcoming.Id}", edit)).StatusCode);
            var rescheduled = await ReadAsync(admin, Register(upcoming.Id));
            Assert.Equal("provisional", rescheduled.GetProperty("rosterState").GetString());
            Assert.Equal(emptyOffering.Id, rescheduled.GetProperty("session").GetProperty("courseOfferingId").GetInt32());
            Assert.Equal(0, Count(rescheduled, "expectedCount"));
            db.Add(new Attendance { ClassSessionId = upcoming.Id, StudentId = baseline.Id, Status = "Present" });
            await db.SaveChangesAsync();
            var finalRegister = await ReadAsync(admin, Register(boundary.Id));
            var setLate = await SaveAsync(admin, boundary.Id, "overview-late",
                new { marks = new[] { Item(dropping.Id, "Late", Version(Row(finalRegister, dropping.Id))) } });
            Assert.Equal(HttpStatusCode.OK, setLate.StatusCode);
            var finalOverview = await ReadAsync(admin, $"{overviewPath}?semesterId={semester.Id}");
            Assert.Equal(3, Count(finalOverview, "sessionsWithMarks"));
            Assert.Equal(5, Count(finalOverview, "recordedCount"));
            Assert.Equal(1, Count(finalOverview, "fullyMarkedSessions"));
            Assert.Equal(8, Count(finalOverview, "verifiedExpectedCount"));
            Assert.Equal(2, Count(finalOverview, "verifiedMarkedCount"));
            Assert.Equal(6, Count(finalOverview, "verifiedUnmarkedCount"));
            Assert.Equal(0.25m, finalOverview.GetProperty("markingCoverage").GetDecimal());
            Assert.Equal(0.5m, finalOverview.GetProperty("presentRate").GetDecimal());
            var recentRows = finalOverview.GetProperty("recentSessions");
            Assert.DoesNotContain(recentRows.EnumerateArray(), row => row.GetProperty("id").GetInt32() == upcoming.Id);
            Assert.Equal("NoStudentsExpected", SessionRow(recentRows, empty.Id).GetProperty("coverage").GetString());
            var fullyMarked = SessionRow(recentRows, boundary.Id);
            Assert.Equal("FullyMarked", fullyMarked.GetProperty("coverage").GetString());
            foreach (var key in new[] { "recordedCount", "markedCount", "expectedCount", "unmarkedCount" })
                Assert.Equal(Count(finalRegister, key), fullyMarked.GetProperty(key).GetInt32());
            await VerifyClassSessionsAsync(db, scope.ServiceProvider.GetRequiredService<IClassSessionRepository>(),
                admin, assigned, unassigned, student, anonymous, offering, otherOffering, semester);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task VerifyClassSessionsAsync(
        SchoolDbContext db, IClassSessionRepository repository, HttpClient admin,
        HttpClient assigned, HttpClient otherTeacher, HttpClient student, HttpClient anonymous,
        CourseOffering studentOffering, CourseOffering testOffering, Semester semester)
    {
        const string directory = "/api/ClassSessions";
        const string overview = directory + "/overview";
        var instant = DateTime.UtcNow.Date.AddDays(6);
        var tiedStart = instant.AddHours(1);
        ClassSession Session(string topic, DateTime start, DateTime end) => new()
        {
            Topic = topic, Description = "Class sessions overview fixture", CourseOfferingId = testOffering.Id,
            StartTime = start, EndTime = end
        };
        var tied = Enumerable.Range(1, 12)
            .Select(number => Session($"Upcoming {number}", tiedStart, tiedStart.AddMinutes(30))).ToArray();
        var starting = Session("Starts at the boundary", instant, instant.AddMinutes(30));
        var ending = Session("Ends at the boundary", instant.AddMinutes(-30), instant);
        var anotherSemester = new Semester
        {
            Name = "Second Semester", AcademicSessionId = semester.AcademicSessionId,
            StartDate = semester.StartDate, EndDate = semester.EndDate,
            EnrollmentStartDate = semester.EnrollmentStartDate, EnrollmentEndDate = semester.EnrollmentEndDate
        };
        db.AddRange(tied);
        db.AddRange(starting, ending, anotherSemester);
        await db.SaveChangesAsync();

        var exact = await repository.GetOverviewAsync(
            new ClassSessionOverviewScope(semester.Id, testOffering.Id), instant, CancellationToken.None);
        Assert.Equal(instant, exact.AsOfUtc);
        Assert.Equal(new ClassSessionOverviewTotals(12, 1, 1), exact.Totals);
        Assert.Equal(tied.Select(row => row.Id).Order().Take(10), exact.Agenda.Select(row => row.Id));
        Assert.All(exact.Agenda, row => Assert.Equal("CSC103", row.CourseCode));

        var query = $"semesterId={semester.Id}&courseOfferingId={testOffering.Id}";
        var live = await ReadAsync(admin, $"{overview}?{query}");
        Assert.Equal(DateTimeKind.Utc, live.GetProperty("asOfUtc").GetDateTime().Kind);
        Assert.Equal(14, Count(live, "upcomingCount"));
        Assert.Equal(10, live.GetProperty("agenda").GetArrayLength());
        Assert.Equal(starting.Id, live.GetProperty("agenda")[1].GetProperty("id").GetInt32());

        foreach (var client in new[] { assigned, otherTeacher, student })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(overview)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(overview)).StatusCode);
        foreach (var badFilter in new[] { "semesterId=0", "semesterId=no", "courseOfferingId=-1", "courseOfferingId=no" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{overview}?{badFilter}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{directory}?semesterId=0")).StatusCode);

        var mismatch = $"semesterId={anotherSemester.Id}&courseOfferingId={testOffering.Id}";
        foreach (var emptyFilter in new[] { mismatch, "semesterId=2147483647", "courseOfferingId=2147483647" })
        {
            var empty = await ReadAsync(admin, $"{overview}?{emptyFilter}");
            Assert.All(empty.GetProperty("totals").EnumerateObject(), total => Assert.Equal(0, total.Value.GetInt32()));
            Assert.Empty(empty.GetProperty("agenda").EnumerateArray());
        }
        var emptyPage = await ReadAsync(admin, $"{directory}?{mismatch}");
        Assert.Equal(0, emptyPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, emptyPage.GetProperty("totalPages").GetInt32());
        Assert.Empty(emptyPage.GetProperty("classSessions").EnumerateArray());

        var from = Uri.EscapeDataString(instant.ToString("O"));
        var to = Uri.EscapeDataString(tiedStart.ToString("O"));
        var filtered = await ReadAsync(admin, $"{directory}?{query}&from={from}&to={to}&pageSize=1");
        Assert.Equal(1, filtered.GetProperty("totalCount").GetInt32());
        var row = Assert.Single(filtered.GetProperty("classSessions").EnumerateArray());
        Assert.Equal(starting.Id, row.GetProperty("id").GetInt32());
        Assert.Equal("CSC103", row.GetProperty("courseCode").GetString());
        var detail = await ReadAsync(admin, $"{directory}/{starting.Id}");
        Assert.True(JsonElement.DeepEquals(row, detail));

        var pageTwo = await ReadAsync(admin, $"{directory}?{query}&from={to}&page=2&pageSize=2");
        Assert.Equal(12, pageTwo.GetProperty("totalCount").GetInt32());
        Assert.Equal(tied.Select(row => row.Id).Order().Skip(2).Take(2),
            pageTwo.GetProperty("classSessions").EnumerateArray().Select(row => row.GetProperty("id").GetInt32()));
        Assert.Equal(14, (await ReadAsync(otherTeacher, $"{directory}?{query}")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await ReadAsync(assigned, $"{directory}?{query}")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await ReadAsync(student, $"{directory}?{query}")).GetProperty("totalCount").GetInt32());
        Assert.True((await ReadAsync(student, $"{directory}?semesterId={semester.Id}&courseOfferingId={studentOffering.Id}"))
            .GetProperty("totalCount").GetInt32() > 0);

        var createBody = new
        {
            courseOfferingId = testOffering.Id, topic = "New session", description = "Lab",
            startTime = instant.AddDays(1), endTime = instant.AddDays(1).AddMinutes(30)
        };
        var created = await admin.PostAsJsonAsync(directory, createBody);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var saved = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("CSC103", saved.GetProperty("courseCode").GetString());
        var edited = await admin.PutAsJsonAsync($"{directory}/{saved.GetProperty("id").GetInt32()}",
            createBody with { topic = "Edited session" });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var editedBody = await edited.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Edited session", editedBody.GetProperty("topic").GetString());
        Assert.Equal("CSC103", editedBody.GetProperty("courseCode").GetString());
    }

    private static string Register(int id) => $"/api/Attendances/class-session/{id}/register";

    private static JsonElement SessionRow(JsonElement rows, int id) =>
        Assert.Single(rows.EnumerateArray(), row => row.GetProperty("id").GetInt32() == id);

    private static object Item(int studentId, string status, string? expectedVersion = null) =>
        new { studentId, status, expectedVersion };

    private static async Task<HttpResponseMessage> SaveAsync(HttpClient client, int id, string key, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/Attendances/class-session/{id}/marks");
        request.Headers.Add("Idempotency-Key", key);
        request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertRowErrorAsync(HttpResponseMessage response, HttpStatusCode status, int studentId, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(body.GetProperty("rowErrors").EnumerateArray(), error =>
            error.GetProperty("studentId").GetInt32() == studentId && error.GetProperty("code").GetString() == code);
    }

    private static int Count(JsonElement register, string key) => register.GetProperty("totals").GetProperty(key).GetInt32();

    private static JsonElement Row(JsonElement register, int studentId) =>
        Assert.Single(register.GetProperty("students").EnumerateArray(), row => row.GetProperty("studentId").GetInt32() == studentId);

    private static string Version(JsonElement row) => row.GetProperty("mark").GetProperty("version").GetString()!;

    private static async Task<HttpClient> LoginAsync(WebApplicationFactory<Program> factory, string email)
    {
        var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password = Password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
                Skip = "Set SCHOOLMS_TEST_SQLSERVER to run the isolated SQL Server attendance workflow.";
        }
    }
}
