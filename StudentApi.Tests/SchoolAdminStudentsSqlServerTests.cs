using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Services.Users;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Tests;

public sealed class SchoolAdminStudentsSqlServerTests
{
    private const string ConnectionVariable = "SCHOOLMS_TEST_SQLSERVER";
    private const string Password = "Student-test-password-42";
    private const string AdminEmail = "admin@example.invalid";
    private const string StudentEmail = "ada@example.invalid";

    [SqlServerFact]
    public async Task SchoolAdminCanRegisterFilterEditAndManageAStudentWithOrdinaryLoginTokens()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            InitialCatalog = $"SchoolManagementStudentTest_{Guid.NewGuid():N}"
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SchoolDatabase"] = connection.ConnectionString
                })));
        using var admin = factory.CreateClient();
        using var studentClient = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        Assert.Equal(connection.InitialCatalog, db.Database.GetDbConnection().Database);

        try
        {
            await db.Database.EnsureCreatedAsync();
            var year = DateTime.UtcNow.Year;
            var adminRole = new Role { Name = "SchoolAdmin" };
            var studentRole = new Role { Name = "Student" };
            var adminUser = new User
            {
                Email = AdminEmail,
                FirstName = "School",
                LastName = "Administrator",
                PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().HashPassword(Password),
                UserRoles = [new UserRole { Role = adminRole }]
            };
            var department = new Department
            {
                Name = "Computing",
                Code = "CMP",
                Faculty = new Faculty { Name = "Science", Code = "SCI" }
            };
            var programme = CreateProgramme("Computer Science", "CS", department);
            var otherProgramme = CreateProgramme("Information Science", "IS", department);
            db.AddRange(adminUser, studentRole, programme, otherProgramme);
            await db.SaveChangesAsync();

            var registration = new
            {
                firstName = "Ada", lastName = "Okafor", email = StudentEmail,
                phoneNumber = "08012345678", password = Password, programmeId = programme.Id,
                admissionYear = year, level = 100
            };
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await admin.PostAsJsonAsync("/api/Students/register", registration)).StatusCode);
            await LoginAsync(admin, AdminEmail);
            var created = await admin.PostAsJsonAsync("/api/Students/register", registration);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var registered = await created.Content.ReadFromJsonAsync<JsonElement>();
            var id = registered.GetProperty("id").GetInt32();
            var userId = registered.GetProperty("userId").GetInt32();
            var matric = $"U-CS/{year}/0001";
            Assert.Equal(matric, registered.GetProperty("matricNumber").GetString());
            Assert.EndsWith($"/api/Students/{id}", created.Headers.Location!.ToString());
            Assert.Equal(HttpStatusCode.Conflict,
                (await admin.PostAsJsonAsync("/api/Students/register", registration)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.PostAsJsonAsync("/api/Students/register",
                    registration with { email = "invalid-level@example.invalid", level = 150 })).StatusCode);
            await LoginAsync(studentClient, StudentEmail);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await studentClient.PostAsJsonAsync("/api/Students/register", registration)).StatusCode);
            var path = $"/api/Students/{id}";
            Assert.Equal(HttpStatusCode.Forbidden,
                (await studentClient.PutAsJsonAsync(path + "/profile", registration)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await studentClient.PatchAsync(path + "/deactivate", null)).StatusCode);

            var details = await admin.GetFromJsonAsync<JsonElement>(path);
            Assert.Equal(year, details.GetProperty("admissionYear").GetInt32());
            Assert.True(details.GetProperty("isActive").GetBoolean());
            Assert.Equal(department.Id, details.GetProperty("departmentId").GetInt32());
            Assert.Equal("Computing", details.GetProperty("departmentName").GetString());
            Assert.Equal(department.FacultyId, details.GetProperty("facultyId").GetInt32());
            Assert.Equal("Science", details.GetProperty("facultyName").GetString());
            Assert.Equal(registration.phoneNumber, details.GetProperty("phoneNumber").GetString());
            var legacyDetails = await studentClient.GetFromJsonAsync<JsonElement>(path);
            Assert.False(legacyDetails.TryGetProperty("isActive", out _));
            Assert.False(legacyDetails.TryGetProperty("phoneNumber", out _));
            var legacyList = await studentClient.GetFromJsonAsync<JsonElement>(
                $"/api/Students?programmeId={otherProgramme.Id}&isActive=false");
            var legacyRow = Assert.Single(legacyList.GetProperty("students").EnumerateArray());
            Assert.False(legacyRow.TryGetProperty("admissionYear", out _));

            var edit = new
            {
                firstName = "Ada", lastName = "Okafor", email = "ada.updated@example.invalid",
                phoneNumber = "08000000000", programmeId = otherProgramme.Id,
                level = 200, admissionYear = year - 1, matricNumber = "ignored"
            };
            Assert.Equal(HttpStatusCode.Conflict,
                (await admin.PutAsJsonAsync(path + "/profile", edit with { email = AdminEmail })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.PutAsJsonAsync(path + "/profile", edit with { email = "invalid" })).StatusCode);
            var updated = await admin.PutAsJsonAsync(path + "/profile", edit);
            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            var profile = await updated.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(edit.email, profile.GetProperty("email").GetString());
            Assert.Equal(edit.phoneNumber, profile.GetProperty("phoneNumber").GetString());
            Assert.Equal(matric, profile.GetProperty("matricNumber").GetString());
            Assert.Equal(100, profile.GetProperty("level").GetInt32());
            Assert.Equal(programme.Id, profile.GetProperty("programmeId").GetInt32());
            Assert.Equal(year, profile.GetProperty("admissionYear").GetInt32());

            var enrollment = new Enrollment
            {
                StudentId = id,
                Status = "Enrolled",
                CourseOffering = new CourseOffering
                {
                    Course = new Course { Name = "Programming", Code = "CS101", Department = department, CreditUnits = 3 },
                    Teacher = new Teacher { Department = department, User = new User { Email = "teacher@example.invalid" } },
                    Semester = new Semester { Name = "First Semester", AcademicSession = new AcademicSession { Name = "2026/2027" } }
                }
            };
            db.Enrollments.Add(enrollment);
            db.Attendances.Add(new Attendance
            {
                StudentId = id,
                Status = "Present",
                ClassSession = new ClassSession
                {
                    CourseOffering = enrollment.CourseOffering,
                    Topic = "Introduction",
                    StartTime = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc)
                }
            });
            await db.SaveChangesAsync();

            var offeredCourse = enrollment.CourseOffering;
            db.CourseOfferings.Add(new CourseOffering
            {
                Course = new Course { Name = "Data Structures", Code = "CS102", Department = department, CreditUnits = 3 },
                TeacherId = offeredCourse.TeacherId,
                SemesterId = offeredCourse.SemesterId
            });
            await db.SaveChangesAsync();

            var roster = $"/api/Enrollments?courseOfferingId={offeredCourse.Id}&semesterId={offeredCourse.SemesterId}&status=eNrOlLeD";
            var fullName = await admin.GetFromJsonAsync<JsonElement>(roster + "&searchTerm=aDa%20%20oK");
            Assert.Equal(enrollment.Id, Assert.Single(fullName.GetProperty("enrollments").EnumerateArray()).GetProperty("id").GetInt32());
            foreach (var wildcard in new[] { "%25", "_", "%5B" })
            {
                var literal = await admin.GetFromJsonAsync<JsonElement>(roster + "&searchTerm=" + wildcard);
                Assert.Equal(0, literal.GetProperty("totalCount").GetInt32());
            }

            var enrollmentOverview = $"/api/Enrollments/overview?semesterId={offeredCourse.SemesterId}";
            Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync(enrollmentOverview)).StatusCode);
            var counts = await admin.GetFromJsonAsync<JsonElement>(enrollmentOverview);
            Assert.Equal(1, counts.GetProperty("totals").GetProperty("totalCount").GetInt32());
            Assert.Equal(new[] { 1, 0 }, counts.GetProperty("breakdown").EnumerateArray()
                .Select(row => row.GetProperty("enrolledCount").GetInt32()));
            var header = await admin.GetFromJsonAsync<JsonElement>($"/api/CourseOfferings/{offeredCourse.Id}");
            Assert.Equal(1, header.GetProperty("activeEnrollmentCount").GetInt32());
            Assert.Equal(1, header.GetProperty("enrollmentCounts").GetProperty("enrolledCount").GetInt32());
            var mine = await studentClient.GetFromJsonAsync<JsonElement>("/api/Enrollments/mine");
            Assert.Equal(enrollment.Id, Assert.Single(mine.GetProperty("enrollments").EnumerateArray()).GetProperty("id").GetInt32());

            var deactivated = await admin.PatchAsync(path + "/deactivate", null);
            Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
            var inactive = await deactivated.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(inactive.GetProperty("isActive").GetBoolean());
            Assert.NotEqual(default, inactive.GetProperty("deactivatedAtUtc").GetDateTime());
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsync(path + "/deactivate", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await studentClient.GetAsync("/api/Auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await studentClient.PostAsJsonAsync("/api/Auth/login", new { email = edit.email, password = Password })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/Enrollments/{enrollment.Id}")).StatusCode);
            var offering = enrollment.CourseOffering;
            var period = $"academicSessionId={offering.Semester.AcademicSessionId}&semesterId={offering.SemesterId}";
            var history = await admin.GetFromJsonAsync<JsonElement>(path + "/enrollments?" + period);
            Assert.Equal(enrollment.Id, Assert.Single(history.GetProperty("enrollments").EnumerateArray()).GetProperty("id").GetInt32());
            var attendance = await admin.GetFromJsonAsync<JsonElement>(path + $"/attendance?{period}&courseId={offering.CourseId}");
            Assert.Equal(1, attendance.GetProperty("totalCount").GetInt32());
            Assert.Equal(1, attendance.GetProperty("statusCounts").GetProperty("present").GetInt32());
            var studentOverview = await admin.GetFromJsonAsync<JsonElement>(
                $"/api/Students/overview?facultyId={department.FacultyId}&departmentId={department.Id}&programmeId={programme.Id}");
            Assert.Equal(1, studentOverview.GetProperty("totals").GetProperty("inactiveStudentCount").GetInt32());
            Assert.Equal("B.Sc.", Assert.Single(studentOverview.GetProperty("breakdown").GetProperty("byProgramme").EnumerateArray())
                .GetProperty("degreeType").GetString());
            var teacherOverview = await admin.GetFromJsonAsync<JsonElement>($"/api/Teachers/overview?departmentId={department.Id}");
            Assert.Equal(1, teacherOverview.GetProperty("totals").GetProperty("assignedTeacherCount").GetInt32());
            Assert.Equal(2, Assert.Single(teacherOverview.GetProperty("breakdown").EnumerateArray()).GetProperty("offeringCount").GetInt32());
            var storedAccount = await db.Users.AsNoTracking().SingleAsync(user => user.Id == userId);
            Assert.Equal(adminUser.Id, storedAccount.DeactivatedByUserId);

            db.Students.AddRange(
                DirectoryStudent(programme, "A", 100, year, false, "Ada"),
                DirectoryStudent(programme, "B", 100, year, true, "Ada"),
                DirectoryStudent(otherProgramme, "C", 100, year, false, "Ada"),
                DirectoryStudent(programme, "D", 200, year, false, "Ada"),
                DirectoryStudent(programme, "E", 100, year - 1, false, "Ada"),
                DirectoryStudent(programme, "F", 100, year, false, "Grace"));
            await db.SaveChangesAsync();
            var searchPath = $"/api/Students?searchTerm=ada%20oka&programmeId={programme.Id}&level=100&admissionYear={year}&isActive=false&pageSize=1&page=2";
            var directory = await admin.GetFromJsonAsync<JsonElement>(searchPath);
            Assert.Equal(2, directory.GetProperty("totalCount").GetInt32());
            Assert.Equal(2, directory.GetProperty("totalPages").GetInt32());
            var row = Assert.Single(directory.GetProperty("students").EnumerateArray());
            Assert.Equal(id, row.GetProperty("id").GetInt32());
            Assert.False(row.GetProperty("isActive").GetBoolean());
            Assert.Equal(year, row.GetProperty("admissionYear").GetInt32());
            Assert.False(row.TryGetProperty("phoneNumber", out _));
            var tiedByName = await admin.GetFromJsonAsync<JsonElement>(searchPath + "&sortBy=lastName");
            Assert.Equal("A", Assert.Single(tiedByName.GetProperty("students").EnumerateArray()).GetProperty("matricNumber").GetString());
            foreach (var term in new[] { "updAted%40", "CS%2F", "kafor", "Ada%20Ok" })
                Assert.Contains((await admin.GetFromJsonAsync<JsonElement>("/api/Students?searchTerm=" + term))
                    .GetProperty("students").EnumerateArray(), item => item.GetProperty("id").GetInt32() == id);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.GetAsync("/api/Students?searchTerm=" + new string('a', 101))).StatusCode);

            var reactivated = await admin.PatchAsync(path + "/reactivate", null);
            Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
            Assert.True((await reactivated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsync(path + "/reactivate", null)).StatusCode);
            var activeAccount = await db.Users.AsNoTracking().SingleAsync(user => user.Id == userId);
            Assert.Null(activeAccount.DeactivatedAtUtc);
            Assert.Null(activeAccount.DeactivatedByUserId);
            await LoginAsync(studentClient, edit.email);

            using var anonymous = factory.CreateClient();
            var publicRegistration = await anonymous.PostAsJsonAsync("/api/Auth/register/student",
                registration with { email = "public@example.invalid" });
            Assert.Equal(HttpStatusCode.Created, publicRegistration.StatusCode);
            var publicProfile = await publicRegistration.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal($"U-CS/{year}/0002", publicProfile.GetProperty("matricNumber").GetString());
            Assert.False(publicProfile.TryGetProperty("admissionYear", out _));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static Programme CreateProgramme(string name, string code, Department department) =>
        new() { Name = name, Code = code, Department = department, StudyType = "Undergraduate", DegreeType = "B.Sc.", DurationInYears = 4 };

    private static Student DirectoryStudent(Programme programme, string matric, int level, int year, bool isActive, string firstName) =>
        new()
        {
            Programme = programme, MatricNumber = matric, Level = level, AdmissionYear = year,
            User = new User { Email = $"{matric}@example.invalid", FirstName = firstName, LastName = "Okafor", IsActive = isActive }
        };

    private static async Task LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password = Password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
    }

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
                Skip = "Set SCHOOLMS_TEST_SQLSERVER to run the isolated SQL Server workflow test.";
        }
    }
}
