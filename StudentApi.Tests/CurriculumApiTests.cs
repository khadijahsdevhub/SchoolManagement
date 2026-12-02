using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Tests;

public sealed class CurriculumApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task BulkAssignmentsValidateTheWholeBatchAndCreateAFirstCurriculumAtomically()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);

        const string curriculum = "/api/Programmes/21/curriculum";
        const string bulk = curriculum + "/assignments/bulk";
        static object Course(int courseId, string classification = "Compulsory") => new { courseId, classification };
        static object Batch(int semesterPosition, params object[] courses) => new { level = 400, semesterPosition, courses };
        var valid = Batch(1, Course(31), Course(33, "Elective"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(bulk, valid)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(bulk, valid)).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");

        foreach (var batch in new[]
        {
            Batch(1), Batch(1, Course(31), Course(31)), Batch(3, Course(31)),
            Batch(1, Course(31), Course(32, "Unknown"))
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(bulk, batch)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(bulk, Batch(1, Course(31), Course(999)))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync("/api/Programmes/999/curriculum/assignments/bulk", valid)).StatusCode);
        Assert.Equal(0, await db.Curricula.CountAsync());
        Assert.Equal(0, await db.CurriculumCourses.CountAsync());

        var created = await client.PostAsJsonAsync(bulk, valid);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var rows = (await created.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToArray();
        Assert.Equal(new[] { 31, 33 }, rows.Select(row => row.GetProperty("courseId").GetInt32()));
        Assert.Equal(new[] { "Compulsory", "Elective" }, rows.Select(row => row.GetProperty("classification").GetString()));
        Assert.All(rows, row => Assert.True(row.GetProperty("assignmentId").GetInt32() > 0));
        Assert.Equal(1, await db.Curricula.CountAsync());
        Assert.Equal(2, await db.CurriculumCourses.CountAsync());

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/Courses/33",
            new { name = "Applied Mathematics", code = "MAT1", creditUnits = 4, departmentId = 12 })).StatusCode);

        db.Courses.Add(new Course { Id = 34, Name = "Third", Code = "THIRD", DepartmentId = 11, CreditUnits = 3 });
        await db.SaveChangesAsync();
        var conflict = await client.PostAsJsonAsync(bulk, Batch(2, Course(34), Course(33), Course(31)));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Duplicate Resource", problem.GetProperty("title").GetString());
        Assert.Equal(new[] { 31, 33 }, problem.GetProperty("courseIds").EnumerateArray().Select(id => id.GetInt32()));
        Assert.Equal(2, await db.CurriculumCourses.CountAsync());
    }

    [Fact]
    public async Task BulkAssignmentsUseTheConfiguredPostgraduateSlot()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        await SeedAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());
        const string curriculum = "/api/Programmes/23/curriculum";
        const string bulk = curriculum + "/assignments/bulk";
        static object Batch(int position) => new
        {
            studyYear = 2, semesterPosition = position,
            courses = new[] { new { courseId = 31, classification = "Compulsory" }, new { courseId = 32, classification = "Elective" } }
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(bulk, Batch(1))).StatusCode);
        var plan = new { slots = new[] { new { studyYear = 1, semesterPosition = 1 }, new { studyYear = 2, semesterPosition = 1 } } };
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(curriculum + "/plan", plan)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(bulk, Batch(2))).StatusCode);
        var created = await client.PostAsJsonAsync(bulk, Batch(1));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var rows = (await created.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToArray();
        Assert.Equal(2, rows.Length);
        Assert.All(rows, row =>
        {
            Assert.Equal(2, row.GetProperty("studyYear").GetInt32());
            Assert.Equal(JsonValueKind.Null, row.GetProperty("level").ValueKind);
        });
    }

    [Fact]
    public async Task PlacementStorageCreatesOneCurriculumAndSharesCatalogueCoursesAcrossProgrammes()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);

        static object Placement(int courseId, int position, int level = 400, string classification = "Compulsory") =>
            new { courseId, level, semesterPosition = position, classification };

        const string curriculum = "/api/Programmes/21/curriculum";
        const string assignments = curriculum + "/assignments";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(curriculum)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(assignments, Placement(31, 1))).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        var empty = await client.GetFromJsonAsync<JsonElement>(curriculum);
        Assert.True(empty.GetProperty("isConfigured").GetBoolean());
        Assert.Equal(new[] { 100, 200, 300, 400 }, empty.GetProperty("availableLevels").EnumerateArray().Select(value => value.GetInt32()));
        Assert.Equal(8, empty.GetProperty("validSlots").GetArrayLength());
        Assert.Empty(empty.GetProperty("courses").EnumerateArray());
        Assert.Equal(0, empty.GetProperty("totals").GetProperty("creditUnits").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Programmes/999/curriculum")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(assignments, Placement(31, 1, 500))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(assignments, Placement(31, 3))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(assignments, Placement(31, 1, classification: "Unknown"))).StatusCode);
        Assert.Equal(0, await db.Curricula.CountAsync());

        var projectOne = await client.PostAsJsonAsync(assignments, Placement(31, 1));
        var projectTwo = await client.PostAsJsonAsync(assignments, Placement(32, 2));
        Assert.Equal(HttpStatusCode.Created, projectOne.StatusCode);
        Assert.Equal(HttpStatusCode.Created, projectTwo.StatusCode);
        var firstId = (await projectOne.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("assignmentId").GetInt32();
        var secondId = (await projectTwo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("assignmentId").GetInt32();
        Assert.Equal(1, await db.Curricula.CountAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(assignments, Placement(31, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{assignments}/{secondId}", Placement(31, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
            $"/api/Programmes/22/curriculum/assignments/{firstId}", Placement(31, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{assignments}/{secondId}", Placement(33, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{assignments}/{secondId}",
            Placement(32, 2, classification: "Elective"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
            "/api/Programmes/22/curriculum/assignments", Placement(33, 1))).StatusCode);
        Assert.Equal(2, await db.Curricula.CountAsync());
        var full = await client.GetFromJsonAsync<JsonElement>(curriculum);
        Assert.Equal(6, full.GetProperty("totals").GetProperty("creditUnits").GetInt32());
        var slice = await client.GetFromJsonAsync<JsonElement>($"{curriculum}?level=400&semesterPosition=2");
        Assert.Equal(secondId, Assert.Single(slice.GetProperty("courses").EnumerateArray()).GetProperty("assignmentId").GetInt32());
        Assert.Equal(1, slice.GetProperty("totals").GetProperty("courseCount").GetInt32());
        Assert.Equal(3, slice.GetProperty("totals").GetProperty("creditUnits").GetInt32());
        Assert.Equal(8, slice.GetProperty("validSlots").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{curriculum}?studyYear=1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/Programmes/21",
            new { name = "Computing", code = "P21", studyType = "Undergraduate", degreeType = "B.Sc.",
                durationInYears = 3, departmentId = 11, requiredCreditUnits = 120 })).StatusCode);
    }

    [Fact]
    public async Task PostgraduatePlanPublishesEmptySlotsAndPreventsInvalidPlacementsAndPlanEdits()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        await SeedAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());

        const string curriculum = "/api/Programmes/23/curriculum";
        var unconfigured = await client.GetFromJsonAsync<JsonElement>(curriculum);
        Assert.False(unconfigured.GetProperty("isConfigured").GetBoolean());
        Assert.Empty(unconfigured.GetProperty("validSlots").EnumerateArray());
        var placement = new { courseId = 31, studyYear = 2, semesterPosition = 1, classification = "Elective" };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{curriculum}/assignments", placement)).StatusCode);
        var first = new { studyYear = 1, semesterPosition = 1 };
        var second = new { studyYear = 1, semesterPosition = 2 };
        var third = new { studyYear = 2, semesterPosition = 1 };
        var config = new { slots = new[] { first, second, third } };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/Programmes/21/curriculum/plan", config)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{curriculum}/plan", new { slots = new[] { first, first } })).StatusCode);
        var plan = await client.PutAsJsonAsync($"{curriculum}/plan", config);
        Assert.Equal(HttpStatusCode.OK, plan.StatusCode);
        var response = await plan.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(response.GetProperty("isConfigured").GetBoolean());
        Assert.Empty(response.GetProperty("availableLevels").EnumerateArray());
        Assert.Equal(3, response.GetProperty("validSlots").GetArrayLength());
        Assert.Empty(response.GetProperty("courses").EnumerateArray());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{curriculum}?studyYear=2&semesterPosition=2")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{curriculum}/assignments",
            new { courseId = 31, studyYear = 2, semesterPosition = 2, classification = "Elective" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync($"{curriculum}/assignments", placement)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{curriculum}/plan", new { slots = new[] { first, second } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{curriculum}/plan", new { slots = new[] { first, third } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{curriculum}/plan", config)).StatusCode);
        var filtered = await client.GetFromJsonAsync<JsonElement>($"{curriculum}?studyYear=2&semesterPosition=1");
        var row = Assert.Single(filtered.GetProperty("courses").EnumerateArray());
        Assert.Equal(2, row.GetProperty("studyYear").GetInt32());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("level").ValueKind);
        var reverse = await client.GetFromJsonAsync<JsonElement>("/api/Courses/31/curriculum-placements");
        Assert.Equal(2, reverse.GetProperty("placements")[0].GetProperty("studyYear").GetInt32());
    }

    [Fact]
    public async Task CourseReverseLookupAndScopedDeleteRespectAuthorizationAndAssignmentOwnership()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);
        db.CurriculumCourses.AddRange(
            new CurriculumCourse
            {
                Id = 40, Curriculum = new Curriculum { ProgrammeId = 21 }, CourseId = 31,
                Level = 200, SemesterPosition = 1, Classification = "Compulsory"
            },
            new CurriculumCourse
            {
                Id = 41, Curriculum = new Curriculum { ProgrammeId = 22 }, CourseId = 31,
                Level = 200, SemesterPosition = 2, Classification = "Elective"
            });
        await db.SaveChangesAsync();

        const string reverse = "/api/Courses/31/curriculum-placements";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(reverse)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(reverse)).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");

        var result = await client.GetFromJsonAsync<JsonElement>(reverse);
        var placements = result.GetProperty("placements").EnumerateArray().ToArray();
        Assert.Equal(new[] { 21, 22 }, placements.Select(row => row.GetProperty("programmeId").GetInt32()));
        Assert.Equal("P21", placements[0].GetProperty("programmeCode").GetString());
        Assert.Equal("Elective", placements[1].GetProperty("classification").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Courses/999/curriculum-placements")).StatusCode);
        var empty = await client.GetFromJsonAsync<JsonElement>("/api/Courses/32/curriculum-placements");
        Assert.Empty(empty.GetProperty("placements").EnumerateArray());

        Assert.Equal(HttpStatusCode.NotFound,
            (await client.DeleteAsync("/api/Programmes/22/curriculum/assignments/40")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/Courses/31",
            new { name = "Project I", code = "PRJ1", creditUnits = 3, departmentId = 12 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/Programmes/21",
            new { name = "Computing", code = "P21", studyType = "Undergraduate", degreeType = "B.Sc.",
                durationInYears = 4, departmentId = 12, requiredCreditUnits = 120 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/Courses/31")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/Programmes/21")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync("/api/Programmes/21/curriculum/assignments/40")).StatusCode);
        result = await client.GetFromJsonAsync<JsonElement>(reverse);
        Assert.Equal(41, Assert.Single(result.GetProperty("placements").EnumerateArray())
            .GetProperty("assignmentId").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/Programmes/21")).StatusCode);

        var catalogue = await client.GetFromJsonAsync<JsonElement>("/api/Courses?departmentId=12&pageSize=1");
        Assert.Equal(1, catalogue.GetProperty("totalCount").GetInt32());
        Assert.Equal(33, Assert.Single(catalogue.GetProperty("courses").EnumerateArray()).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task CatalogueDepartmentSearchFiltersBeforePaging()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);
        var facultyId = await db.Faculties.Select(faculty => faculty.Id).SingleAsync();
        db.Departments.Add(new Department { Id = 13, Name = "Computing Services", Code = "CSV", FacultyId = facultyId });
        db.Courses.AddRange(
            new Course { Id = 34, Name = "Computing Methods", Code = "CM", DepartmentId = 12, CreditUnits = 3 },
            new Course { Id = 35, Name = "Office Systems", Code = "OS", DepartmentId = 13, CreditUnits = 3 });
        await db.SaveChangesAsync();

        const string search = "/api/Courses?searchTerm=%20pUtInG%20&sortBy=id&pageSize=1";
        const string url = search + "&departmentIds=11&departmentIds=12&departmentIds=11";
        var expectedIds = new[] { 31, 32, 34 };
        for (var index = 0; index < expectedIds.Length; index++)
        {
            var response = await client.GetFromJsonAsync<JsonElement>(url + $"&page={index + 1}");
            Assert.Equal(3, response.GetProperty("totalCount").GetInt32());
            Assert.Equal(3, response.GetProperty("totalPages").GetInt32());
            var course = Assert.Single(response.GetProperty("courses").EnumerateArray());
            Assert.Equal(expectedIds[index], course.GetProperty("id").GetInt32());
            Assert.Equal(index < 2 ? "Computing" : "Mathematics", course.GetProperty("departmentName").GetString());
        }
        var legacy = await client.GetFromJsonAsync<JsonElement>(search + "&departmentId=11");
        Assert.Equal(2, legacy.GetProperty("totalCount").GetInt32());
        var unrestricted = await client.GetFromJsonAsync<JsonElement>(search);
        Assert.Equal(4, unrestricted.GetProperty("totalCount").GetInt32());
        var empty = await client.GetFromJsonAsync<JsonElement>(search + "&departmentIds=999");
        Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());

        foreach (var invalid in new[] { "departmentId=11&departmentIds=12", "departmentId=11&departmentId=12",
                     "departmentIds=", "departmentIds=0", "departmentIds=-1", "departmentIds=abc" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/Courses?" + invalid)).StatusCode);
    }

    [Fact]
    public async Task SemesterPositionIsReturnedAndLegacyEditsPreserveIt()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var start = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(4);
        db.AcademicSessions.Add(new AcademicSession { Id = 61, Name = "2026/2027", StartDate = start, EndDate = end });
        await db.SaveChangesAsync();

        var legacy = new { name = " First Semester ", academicSessionId = 61, startDate = start, endDate = end,
            enrollmentStartDate = start, enrollmentEndDate = start.AddDays(10) };
        var created = await client.PostAsJsonAsync("/api/Semesters", legacy);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var row = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, row.GetProperty("semesterPosition").GetInt32());
        var id = row.GetProperty("id").GetInt32();
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/Semesters/{id}");
        Assert.Equal(1, detail.GetProperty("semesterPosition").GetInt32());
        var list = await client.GetFromJsonAsync<JsonElement>("/api/Semesters?academicSessionId=61");
        Assert.Equal(1, list.GetProperty("semesters")[0].GetProperty("semesterPosition").GetInt32());

        var edit = await client.PutAsJsonAsync($"/api/Semesters/{id}", legacy with { name = "Autumn" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal(1, (await edit.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("semesterPosition").GetInt32());

        var fields = JsonSerializer.SerializeToElement(legacy with { name = "Autumn" }).EnumerateObject()
            .ToDictionary(field => field.Name, field => (object?)field.Value);
        fields["semesterPosition"] = 3;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/Semesters/{id}", fields)).StatusCode);
        fields["semesterPosition"] = 2;
        var changed = await client.PutAsJsonAsync($"/api/Semesters/{id}", fields);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(2, (await changed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("semesterPosition").GetInt32());
        fields["semesterPosition"] = null;
        var cleared = await client.PutAsJsonAsync($"/api/Semesters/{id}", fields);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await cleared.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("semesterPosition").ValueKind);
    }

    [Fact]
    public async Task ScheduledCurriculumAndBulkOfferingCreationShareSlotAndDepartmentRules()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);
        db.AcademicSessions.Add(new AcademicSession { Id = 61, Name = "2026/2027" });
        db.Semesters.AddRange(
            new Semester { Id = 62, Name = "Autumn", AcademicSessionId = 61, SemesterPosition = 2 },
            new Semester { Id = 63, Name = "Spring", AcademicSessionId = 61, SemesterPosition = 2 },
            new Semester { Id = 64, Name = "Summer", AcademicSessionId = 61 });
        db.Teachers.AddRange(
            new Teacher { Id = 71, DepartmentId = 11, User = new User { FirstName = "Ada", Email = "ada@example.invalid" } },
            new Teacher { Id = 72, DepartmentId = 12, User = new User { FirstName = "Grace", LastName = "Hopper", Email = "grace@example.invalid" } },
            new Teacher { Id = 73, DepartmentId = 12, User = new User { FirstName = "Inactive", Email = "inactive@example.invalid", IsActive = false } });
        await db.SaveChangesAsync();

        const string bulk = "/api/CourseOfferings/bulk";
        const string term = "/api/CourseOfferings/curriculum?semesterId=62&semesterPosition=2";
        static object Placement(int courseId, string classification = "Compulsory") =>
            new { courseId, level = 200, semesterPosition = 2, classification };
        static object Row(int courseId, int teacherId) => new { courseId, teacherId };
        static object Batch(int programmeId, params object[] courses) =>
            new { programmeId, semesterId = 62, semesterPosition = 2, level = 200, courses };

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(bulk, Batch(21, Row(33, 72)))).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        var unconfigured = await client.GetFromJsonAsync<JsonElement>(term + "&programmeId=23&studyYear=1");
        Assert.False(unconfigured.GetProperty("isConfigured").GetBoolean());
        Assert.Empty(unconfigured.GetProperty("courses").EnumerateArray());
        var missingPlan = await client.PostAsJsonAsync(bulk, new
        {
            programmeId = 23, semesterId = 62, semesterPosition = 2, studyYear = 1,
            courses = new[] { Row(33, 72) }
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingPlan.StatusCode);
        var missingPlanProblem = await missingPlan.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(33, Assert.Single(missingPlanProblem.GetProperty("courseIds").EnumerateArray()).GetInt32());
        var empty = await client.GetFromJsonAsync<JsonElement>(term + "&programmeId=21&level=200");
        Assert.True(empty.GetProperty("isConfigured").GetBoolean());
        Assert.Empty(empty.GetProperty("courses").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.GetAsync("/api/CourseOfferings/curriculum?programmeId=21&semesterId=62&level=200")).StatusCode);

        const string assignments = "/api/Programmes/21/curriculum/assignments";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(assignments, Placement(31))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(assignments, Placement(33, "Elective"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
            "/api/Programmes/22/curriculum/assignments", Placement(33))).StatusCode);

        var mismatchedRead = await client.GetAsync(
            "/api/CourseOfferings/curriculum?programmeId=21&semesterId=62&level=200&semesterPosition=1");
        Assert.Equal(HttpStatusCode.BadRequest, mismatchedRead.StatusCode);
        var mismatch = await mismatchedRead.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Semester 62 has semesterPosition 2. The request supplied 1.", mismatch.GetProperty("detail").GetString());
        var mismatchedWrite = await client.PostAsJsonAsync(bulk, new
        {
            programmeId = 21, semesterId = 62, semesterPosition = 1, level = 200,
            courses = new[] { Row(33, 72) }
        });
        Assert.Equal(HttpStatusCode.BadRequest, mismatchedWrite.StatusCode);
        var mismatchProblem = await mismatchedWrite.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(mismatch.GetProperty("detail").GetString(), mismatchProblem.GetProperty("detail").GetString());
        Assert.Equal(33, mismatchProblem.GetProperty("courseIds")[0].GetInt32());
        Assert.Equal(0, await db.CourseOfferings.CountAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(
            "/api/CourseOfferings/curriculum?programmeId=21&semesterId=64&level=200&semesterPosition=2")).StatusCode);

        var instructors = await client.GetFromJsonAsync<JsonElement>("/api/Teachers/department/12?isActive=true&pageSize=1");
        Assert.Equal(1, instructors.GetProperty("totalCount").GetInt32());
        Assert.Equal(72, instructors.GetProperty("teachers")[0].GetProperty("id").GetInt32());

        foreach (var teacherId in new[] { 71, 73, 999 })
        {
            var invalid = await client.PostAsJsonAsync(bulk, Batch(21, Row(31, 71), Row(33, teacherId)));
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            var problem = await invalid.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(33, Assert.Single(problem.GetProperty("courseIds").EnumerateArray()).GetInt32());
            Assert.Equal(0, await db.CourseOfferings.CountAsync());
        }
        var outside = await client.PostAsJsonAsync(bulk, Batch(21, Row(31, 71), Row(32, 71)));
        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);
        Assert.Equal(0, await db.CourseOfferings.CountAsync());

        var created = await client.PostAsJsonAsync(bulk, Batch(21, Row(33, 72)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdRow = Assert.Single((await created.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
        var offeringId = createdRow.GetProperty("id").GetInt32();
        var shared = await client.GetFromJsonAsync<JsonElement>(term + "&programmeId=22&level=200");
        Assert.Equal(61, shared.GetProperty("academicSessionId").GetInt32());
        var row = Assert.Single(shared.GetProperty("courses").EnumerateArray());
        Assert.Equal(offeringId, row.GetProperty("offeringId").GetInt32());
        Assert.Equal("Grace Hopper", row.GetProperty("teacherName").GetString());
        Assert.Equal("Mathematics", row.GetProperty("departmentName").GetString());
        Assert.Equal("Compulsory", row.GetProperty("classification").GetString());

        var sharedConflict = await client.PostAsJsonAsync(bulk, Batch(22, Row(33, 72)));
        Assert.Equal(HttpStatusCode.Conflict, sharedConflict.StatusCode);
        var conflict = await client.PostAsJsonAsync(bulk, Batch(21, Row(31, 71), Row(33, 72)));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var conflictProblem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(33, Assert.Single(conflictProblem.GetProperty("courseIds").EnumerateArray()).GetInt32());
        Assert.Equal(33, (await db.CourseOfferings.SingleAsync()).CourseId);

        var both = await client.PostAsJsonAsync(bulk, new
        {
            programmeId = 21, semesterId = 63, semesterPosition = 2, level = 200,
            courses = new[] { Row(31, 71), Row(33, 72) }
        });
        Assert.Equal(HttpStatusCode.Created, both.StatusCode);
        var bothRows = await both.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { 31, 33 }, bothRows.EnumerateArray().Select(offering => offering.GetProperty("courseId").GetInt32()));
        Assert.Equal(3, await db.CourseOfferings.CountAsync());
    }

    private WebApplicationFactory<Program> CreateApp()
    {
        var databaseName = Guid.NewGuid().ToString();
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<SchoolDbContext>>();
                services.AddDbContext<SchoolDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        });
    }

    private static async Task SeedAsync(SchoolDbContext db)
    {
        var faculty = new Faculty { Name = "Science", Code = "SCI" };
        db.Departments.AddRange(
            new Department { Id = 11, Name = "Computing", Code = "CPT", Faculty = faculty },
            new Department { Id = 12, Name = "Mathematics", Code = "MAT", Faculty = faculty });
        db.Programmes.AddRange(
            new Programme { Id = 21, Name = "Computing", Code = "P21", DepartmentId = 11,
                StudyType = "Undergraduate", DegreeType = "B.Sc.", DurationInYears = 4 },
            new Programme { Id = 22, Name = "Software Engineering", Code = "P22", DepartmentId = 11,
                StudyType = "Undergraduate", DegreeType = "B.Sc.", DurationInYears = 4 },
            new Programme { Id = 23, Name = "Advanced Computing", Code = "P23", DepartmentId = 11,
                StudyType = "Postgraduate", DegreeType = "M.Sc.", DurationInYears = 2 });
        db.Courses.AddRange(
            new Course { Id = 31, Name = "Project I", Code = "PRJ1", CreditUnits = 3, DepartmentId = 11 },
            new Course { Id = 32, Name = "Project II", Code = "PRJ2", CreditUnits = 3, DepartmentId = 11 },
            new Course { Id = 33, Name = "Mathematics", Code = "MAT1", CreditUnits = 4, DepartmentId = 12 });
        await db.SaveChangesAsync();
    }
}
