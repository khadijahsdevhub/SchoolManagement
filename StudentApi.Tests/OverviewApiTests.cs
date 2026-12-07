using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Tests;

public sealed class OverviewApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task SchoolWideTotalsIncludeEveryDirectoryPageAndZeroCountRows()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        await SeedAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());

        var faculties = (await client.GetFromJsonAsync<FacultyOverviewResponse>(
            "/api/Faculties/overview?page=2&pageSize=1&sortBy=code&sortDescending=true"))!;
        Assert.Null(faculties.Scope.FacultyId);
        Assert.Null(faculties.Scope.FacultyName);
        Assert.Empty(faculties.Scope.Faculties);
        Assert.Equal(new FacultyOverviewTotals(3, 3, 3, 3), faculties.Totals);
        Assert.Equal(new[] { "Arts", "Empty", "Science" }, faculties.Breakdown.Select(row => row.Name));
        Assert.Contains(faculties.Breakdown, row => row.Name == "Empty" && row.StudentCount == 0 && row.TeacherCount == 0);

        var departments = (await client.GetFromJsonAsync<DepartmentOverviewResponse>(
            "/api/Departments/overview?page=2&pageSize=1&sortBy=code&sortDescending=true"))!;
        Assert.Equal(new DepartmentOverviewTotals(3, 3, 3, 3), departments.Totals);
        Assert.Equal(new[] { 11, 12, 13 }, departments.Breakdown.Select(row => row.Id));
        Assert.Equal("Arts", departments.Breakdown[0].FacultyName);
        Assert.Equal("Science", departments.Breakdown[1].FacultyName);
        Assert.Equal(0, departments.Breakdown[2].StudentCount);
        Assert.Equal(0, departments.Breakdown[2].TeacherCount);

        var facultyPage = (await client.GetFromJsonAsync<SchoolManagementASPBackend.DTOs.Faculties.FacultyPaginationResponse>(
            "/api/Faculties?page=2&pageSize=1&sortBy=studentCount&sortDescending=true"))!;
        Assert.Equal(3, facultyPage.TotalPages);
        Assert.Equal("Arts", Assert.Single(facultyPage.Faculties).Name);
        var departmentPage = await client.GetFromJsonAsync<JsonElement>(
            "/api/Departments?page=2&pageSize=1&sortBy=studentCount&sortDescending=true");
        Assert.Equal(3, departmentPage.GetProperty("totalPages").GetInt32());
        Assert.Equal(11, Assert.Single(departmentPage.GetProperty("departments").EnumerateArray()).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task ScopesUseDistinctIdsAndPreserveFacultiesWithNoDepartments()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var selected = await SeedAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());

        var query = $"facultyIds={selected.Science}&facultyIds={selected.Empty}&facultyIds={selected.Science}";
        var faculties = (await client.GetFromJsonAsync<FacultyOverviewResponse>($"/api/Faculties/overview?{query}"))!;
        Assert.Equal(new FacultyOverviewTotals(2, 2, 2, 2), faculties.Totals);
        Assert.Null(faculties.Scope.FacultyId);
        Assert.Equal(new[] { "Science", "Empty" }, faculties.Scope.Faculties.Select(faculty => faculty.Name));
        Assert.Equal(new[] { "Empty", "Science" }, faculties.Breakdown.Select(row => row.Name));

        var departments = (await client.GetFromJsonAsync<DepartmentOverviewResponse>($"/api/Departments/overview?{query}"))!;
        Assert.Equal(new DepartmentOverviewTotals(2, 2, 2, 2), departments.Totals);
        Assert.Equal(new[] { 12, 13 }, departments.Breakdown.Select(row => row.Id));
        Assert.Equal(faculties.Scope.Faculties, departments.Scope.Faculties);

        var empty = (await client.GetFromJsonAsync<DepartmentOverviewResponse>(
            $"/api/Departments/overview?facultyId={selected.Empty}"))!;
        Assert.Equal(selected.Empty, empty.Scope.FacultyId);
        Assert.Equal("Empty", empty.Scope.FacultyName);
        Assert.Equal(new DepartmentOverviewTotals(0, 0, 0, 0), empty.Totals);
        Assert.Empty(empty.Breakdown);

        var emptyFaculty = (await client.GetFromJsonAsync<FacultyOverviewResponse>(
            $"/api/Faculties/overview?facultyIds={selected.Empty}&facultyIds={selected.Empty}"))!;
        Assert.Equal(new FacultyOverviewTotals(1, 0, 0, 0), emptyFaculty.Totals);
        Assert.Equal(selected.Empty, Assert.Single(emptyFaculty.Breakdown).Id);
    }

    [Theory]
    [InlineData("/api/Faculties/overview")]
    [InlineData("/api/Departments/overview")]
    public async Task RequiresSchoolAdminAndRejectsInvalidOrMissingFacultyIds(string route)
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(route)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(route)).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var selected = await SeedAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());

        foreach (var query in new[] { "facultyId=0", "facultyId=", "facultyId=no", "facultyId=1&facultyId=-1",
                     "facultyIds=1&facultyIds=-1", "facultyIds=", "facultyIds=no", "facultyId=1&facultyIds=1" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{route}?{query}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{route}?facultyId=999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"{route}?facultyIds={selected.Science}&facultyIds=999")).StatusCode);
    }

    [Fact]
    public async Task DepartmentDirectoryFiltersByCourseAndSortsByCatalogueCount()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var selected = await SeedAsync(db);
        db.Courses.AddRange(
            new Course { Id = 61, Name = "Introduction", Code = "CS101", DepartmentId = 12, CreditUnits = 3 },
            new Course { Id = 62, Name = "Advanced", Code = "CS201", DepartmentId = 12, CreditUnits = 3 },
            new Course { Id = 63, Name = "History", Code = "AR101", DepartmentId = 11, CreditUnits = 3 });
        await db.SaveChangesAsync();

        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/Departments?courseId=61")).StatusCode);
        var basic = await client.GetFromJsonAsync<JsonElement>("/api/Departments");
        Assert.False(basic.GetProperty("departments")[0].TryGetProperty("courseCount", out _));
        var basicDetails = await client.GetFromJsonAsync<JsonElement>("/api/Departments/12");
        Assert.False(basicDetails.TryGetProperty("courseCount", out _));
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");

        var filtered = await client.GetFromJsonAsync<JsonElement>(
            $"/api/Departments?facultyId={selected.Science}&courseId=61&pageSize=1");
        Assert.Equal(1, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, filtered.GetProperty("totalPages").GetInt32());
        var department = Assert.Single(filtered.GetProperty("departments").EnumerateArray());
        Assert.Equal(12, department.GetProperty("id").GetInt32());
        Assert.Equal(2, department.GetProperty("courseCount").GetInt32());
        var details = await client.GetFromJsonAsync<JsonElement>("/api/Departments/12");
        Assert.Equal(2, details.GetProperty("courseCount").GetInt32());
        var emptyDetails = await client.GetFromJsonAsync<JsonElement>("/api/Departments/13");
        Assert.Equal(0, emptyDetails.GetProperty("courseCount").GetInt32());

        var ascending = await client.GetFromJsonAsync<JsonElement>("/api/Departments?sortBy=courseCount&pageSize=1");
        Assert.Equal(0, ascending.GetProperty("departments")[0].GetProperty("courseCount").GetInt32());
        var descending = await client.GetFromJsonAsync<JsonElement>(
            "/api/Departments?sortBy=courseCount&sortDescending=true&pageSize=1");
        Assert.Equal(2, descending.GetProperty("departments")[0].GetProperty("courseCount").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/Departments?courseId=0")).StatusCode);
    }

    [Fact]
    public async Task ProgrammeDirectoryAndOverviewApplyTheirDepartmentScopes()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var selected = await SeedAsync(db);
        db.Departments.Add(new Department { Id = 14, Name = "Empty", Code = "EMPTY", FacultyId = selected.Empty });
        db.Programmes.AddRange(
            new Programme { Id = 24, Name = "Applied Science", Code = "APP", DepartmentId = 12, DegreeType = "B.Sc." },
            new Programme { Id = 25, Name = "Engineering", Code = "SCI-ENG", DepartmentId = 13, DegreeType = "B.Sc." },
            new Programme { Id = 26, Name = "Social Science", Code = "SOC", DepartmentId = 11, DegreeType = "M.Sc." });
        await db.SaveChangesAsync();

        const string route = "/api/Programmes";
        var legacy = await client.GetFromJsonAsync<JsonElement>(
            $"{route}?departmentId=12&sortBy=studentCount&sortDescending=true&pageSize=1");
        Assert.Equal(22, Assert.Single(legacy.GetProperty("programmes").EnumerateArray()).GetProperty("id").GetInt32());
        Assert.Equal(2, legacy.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, legacy.GetProperty("totalPages").GetInt32());

        const string selection = "departmentIds=13&departmentIds=12&departmentIds=12";
        var filtered = await client.GetFromJsonAsync<JsonElement>(
            $"{route}?{selection}&searchTerm=%20SCI%20&sortBy=studentCount&sortDescending=true&page=2&pageSize=1");
        Assert.Equal(3, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, filtered.GetProperty("totalPages").GetInt32());
        Assert.Equal(24, Assert.Single(filtered.GetProperty("programmes").EnumerateArray()).GetProperty("id").GetInt32());
        var lastPage = await client.GetFromJsonAsync<JsonElement>(
            $"{route}?{selection}&searchTerm=sci&sortBy=studentCount&sortDescending=true&page=3&pageSize=1");
        Assert.Equal(25, Assert.Single(lastPage.GetProperty("programmes").EnumerateArray()).GetProperty("id").GetInt32());

        var all = (await client.GetFromJsonAsync<ProgrammeOverviewResponse>($"{route}/overview"))!;
        Assert.Empty(all.Scope.DepartmentIds);
        Assert.Equal(new ProgrammeOverviewTotals(6, 3, 3), all.Totals);
        var overview = (await client.GetFromJsonAsync<ProgrammeOverviewResponse>(
            $"{route}/overview?{selection}&pageSize=1"))!;
        Assert.Equal(new[] { 12, 13 }, overview.Scope.DepartmentIds);
        Assert.Equal(new ProgrammeOverviewTotals(4, 2, 2), overview.Totals);
        Assert.Equal(2, overview.Breakdown.Single(row => row.Id == 22).StudentCount);
        Assert.Equal(3, overview.Breakdown.Count(row => row.StudentCount == 0));
        Assert.Contains(new ProgrammeDegreeTypeRow("B.Sc.", 2), overview.DegreeTypeBreakdown);
        Assert.Equal(overview.Totals.ProgrammeCount, overview.DegreeTypeBreakdown.Sum(row => row.ProgrammeCount));
        var empty = (await client.GetFromJsonAsync<ProgrammeOverviewResponse>(
            $"{route}/overview?departmentId=14"))!;
        Assert.Equal(new[] { 14 }, empty.Scope.DepartmentIds);
        Assert.Equal(new ProgrammeOverviewTotals(0, 0, 0), empty.Totals);
        Assert.Empty(empty.Breakdown);
        Assert.Empty(empty.DegreeTypeBreakdown);

        foreach (var endpoint in new[] { route, $"{route}/overview" })
        foreach (var query in new[] { "departmentId=12&departmentIds=12", "departmentId=12&departmentId=13",
                     "departmentId=", "departmentId=no", "departmentIds=", "departmentIds=12&departmentIds=-1",
                     "departmentIds=12&departmentIds=no", "departmentId=0" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{endpoint}?{query}")).StatusCode);

        var unknown = await client.GetFromJsonAsync<JsonElement>($"{route}?departmentId=999");
        Assert.Equal(0, unknown.GetProperty("totalCount").GetInt32());
        Assert.Empty(unknown.GetProperty("programmes").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"{route}/overview?departmentIds=12&departmentIds=999")).StatusCode);
    }

    [Fact]
    public async Task ProgrammeRosterAndLevelBucketsCountInactiveStudentsAndPageFilteredRows()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var selected = await SeedAsync(db);
        var inactive = await db.Students.SingleAsync(student => student.Id == 41);
        inactive.Level = 200;
        inactive.AdmissionYear = 2024;
        var active = await db.Students.SingleAsync(student => student.Id == 42);
        active.Level = 100;
        active.AdmissionYear = 2025;
        (await db.Users.SingleAsync(user => user.Id == 32)).FirstName = "Ada";
        db.Students.Add(new Student
            { Id = 44, UserId = 34, ProgrammeId = 22, Level = 200, AdmissionYear = 2024, MatricNumber = "004" });
        await db.SaveChangesAsync();

        const string detailsRoute = "/api/Programmes/22";
        const string rosterRoute = detailsRoute + "/students";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(rosterRoute)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(rosterRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/Programmes/overview")).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");

        var details = await client.GetFromJsonAsync<JsonElement>(detailsRoute);
        Assert.Equal(selected.Science, details.GetProperty("facultyId").GetInt32());
        Assert.Equal("Science", details.GetProperty("facultyName").GetString());
        var groups = details.GetProperty("studentCountsByLevel").EnumerateArray().ToArray();
        Assert.Equal(new[] { 100, 200 }, groups.Select(group => group.GetProperty("level").GetInt32()));
        Assert.Equal(new[] { 1, 2 }, groups.Select(group => group.GetProperty("studentCount").GetInt32()));
        var roster = await client.GetFromJsonAsync<JsonElement>(rosterRoute);
        Assert.Equal(3, details.GetProperty("studentCount").GetInt32());
        Assert.Equal(3, roster.GetProperty("totalCount").GetInt32());
        Assert.Equal(41, roster.GetProperty("students")[0].GetProperty("id").GetInt32());

        var filtered = await client.GetFromJsonAsync<JsonElement>(
            $"{rosterRoute}?level=200&admissionYear=2024&sortBy=lastName&sortDescending=true&page=2&pageSize=1");
        Assert.Equal(2, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, filtered.GetProperty("totalPages").GetInt32());
        Assert.Equal(44, filtered.GetProperty("students")[0].GetProperty("id").GetInt32());
        Assert.Equal(2024, filtered.GetProperty("students")[0].GetProperty("admissionYear").GetInt32());
        var descending = await client.GetFromJsonAsync<JsonElement>($"{rosterRoute}?sortBy=matricNumber&sortDescending=true");
        Assert.Equal(44, descending.GetProperty("students")[0].GetProperty("id").GetInt32());
        var firstName = await client.GetFromJsonAsync<JsonElement>($"{rosterRoute}?sortBy=firstName&pageSize=1");
        Assert.Equal(42, firstName.GetProperty("students")[0].GetProperty("id").GetInt32());
        var noMatches = await client.GetFromJsonAsync<JsonElement>($"{rosterRoute}?level=100&admissionYear=2024");
        Assert.Equal(0, noMatches.GetProperty("totalCount").GetInt32());
        var empty = await client.GetFromJsonAsync<JsonElement>("/api/Programmes/23");
        Assert.Equal(0, empty.GetProperty("studentCount").GetInt32());
        Assert.Empty(empty.GetProperty("studentCountsByLevel").EnumerateArray());
        var emptyRoster = await client.GetFromJsonAsync<JsonElement>("/api/Programmes/23/students");
        Assert.Empty(emptyRoster.GetProperty("students").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Programmes/999/students")).StatusCode);
        foreach (var query in new[] { "level=0", "admissionYear=2024%2F2025", "sortBy=unknown", "pageSize=101" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{rosterRoute}?{query}")).StatusCode);
    }

    [Fact]
    public async Task CourseDirectoryOverviewAndOwnerMoveUseTheRequestedCatalogueScope()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var (science, _) = await SeedAsync(db);
        await SeedCourseScheduleAsync(db);

        var directory = await client.GetFromJsonAsync<JsonElement>(
            $"/api/Courses?facultyId={science}&departmentId=12&searchTerm=%20lab%20&sortBy=code&sortDescending=true&pageSize=1&page=2");
        Assert.Equal(2, directory.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, directory.GetProperty("totalPages").GetInt32());
        var course = Assert.Single(directory.GetProperty("courses").EnumerateArray());
        Assert.Equal(61, course.GetProperty("id").GetInt32());
        Assert.Equal(science, course.GetProperty("facultyId").GetInt32());
        Assert.Equal("Science", course.GetProperty("facultyName").GetString());

        var overview = await client.GetFromJsonAsync<JsonElement>($"/api/Courses/overview?facultyId={science}&semesterId=72&pageSize=1");
        var totals = overview.GetProperty("totals");
        Assert.Equal(4, totals.GetProperty("courseCount").GetInt32());
        Assert.Equal(2, totals.GetProperty("departmentCount").GetInt32());
        Assert.Equal(10, totals.GetProperty("totalCreditUnits").GetInt64());
        Assert.Equal(1, totals.GetProperty("offeredCourseCount").GetInt32());
        Assert.Equal(2, overview.GetProperty("byDepartment").GetArrayLength());
        Assert.Equal(3, overview.GetProperty("byCreditUnits").EnumerateArray()
            .Single(bucket => bucket.GetProperty("creditUnits").GetInt32() == 3).GetProperty("courseCount").GetInt32());

        var empty = await client.GetFromJsonAsync<JsonElement>($"/api/Courses/overview?facultyId={science}&departmentId=11&semesterId=72");
        Assert.Equal(0, empty.GetProperty("totals").GetProperty("offeredCourseCount").GetInt32());
        Assert.Empty(empty.GetProperty("byDepartment").EnumerateArray());
        Assert.Empty(empty.GetProperty("byCreditUnits").EnumerateArray());
        var unselected = await client.GetFromJsonAsync<JsonElement>("/api/Courses/overview");
        Assert.Equal(JsonValueKind.Null, unselected.GetProperty("totals").GetProperty("offeredCourseCount").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Courses/overview?semesterId=999")).StatusCode);

        var updated = await client.PutAsJsonAsync("/api/Courses/65",
            new { name = "Lecture", code = "LECT", creditUnits = 1, departmentId = 13 });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var moved = await updated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(13, moved.GetProperty("departmentId").GetInt32());
        Assert.Equal("Zoology", moved.GetProperty("departmentName").GetString());
        Assert.Equal(science, moved.GetProperty("facultyId").GetInt32());
        Assert.Equal("Science", moved.GetProperty("facultyName").GetString());
        var details = await client.GetFromJsonAsync<JsonElement>("/api/Courses/65");
        Assert.Equal(science, details.GetProperty("facultyId").GetInt32());
    }

    [Fact]
    public async Task OfferingAndSemesterFiltersPageChronologicallyAndProtectReferencedOfferings()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedAsync(db);
        await SeedCourseScheduleAsync(db);
        db.Enrollments.Add(new Enrollment { StudentId = 41, CourseOfferingId = 83, Status = "Enrolled" });
        db.ClassSessions.Add(new ClassSession { CourseOfferingId = 85, Topic = "Lab" });
        await db.SaveChangesAsync();

        var recent = await client.GetFromJsonAsync<JsonElement>(
            "/api/CourseOfferings?courseId=61&sortBy=semesterStartDate&sortDescending=true&pageSize=3");
        Assert.Equal(4, recent.GetProperty("totalCount").GetInt32());
        var offerings = recent.GetProperty("courseOfferings").EnumerateArray().ToArray();
        Assert.Equal(new[] { 83, 82, 81 }, offerings.Select(offering => offering.GetProperty("id").GetInt32()));
        Assert.All(offerings, offering => Assert.Equal(61, offering.GetProperty("courseId").GetInt32()));
        Assert.Equal(92, offerings[0].GetProperty("academicSessionId").GetInt32());
        Assert.Equal("2026/2027", offerings[0].GetProperty("academicSessionName").GetString());

        var scoped = await client.GetFromJsonAsync<JsonElement>(
            "/api/CourseOfferings?courseId=61&academicSessionId=91&semesterId=72&pageSize=1");
        Assert.Equal(1, scoped.GetProperty("totalCount").GetInt32());
        Assert.Equal(82, scoped.GetProperty("courseOfferings")[0].GetProperty("id").GetInt32());
        var semesters = await client.GetFromJsonAsync<JsonElement>("/api/Semesters?academicSessionId=91&pageSize=1&page=2");
        Assert.Equal(2, semesters.GetProperty("totalCount").GetInt32());
        Assert.Equal(72, semesters.GetProperty("semesters")[0].GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/CourseOfferings/83")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/CourseOfferings/85")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/CourseOfferings/81")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/CourseOfferings",
            new { courseId = 61, teacherId = 52, semesterId = 72 })).StatusCode);
    }

    [Fact]
    public async Task OfferingDirectoryFiltersBeforePagingAndSortsActiveCountsWithStableTies()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);

        var filtered = await client.GetFromJsonAsync<JsonElement>(
            "/api/CourseOfferings?courseId=62&academicSessionId=92&semesterId=73&departmentId=12&teacherId=52&searchTerm=aB2&pageSize=1");
        Assert.Equal(1, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(85, filtered.GetProperty("courseOfferings")[0].GetProperty("id").GetInt32());
        var wrongTeacher = await client.GetFromJsonAsync<JsonElement>(
            "/api/CourseOfferings?courseId=62&academicSessionId=92&semesterId=73&departmentId=12&teacherId=53&searchTerm=aB2");
        Assert.Equal(0, wrongTeacher.GetProperty("totalCount").GetInt32());

        const string byName = "/api/CourseOfferings?searchTerm=cIeNcE%20lA&sortBy=activeEnrollmentCount&pageSize=1";
        var ascending = await client.GetFromJsonAsync<JsonElement>(byName);
        Assert.Equal(86, ascending.GetProperty("courseOfferings")[0].GetProperty("id").GetInt32());
        var descending = await client.GetFromJsonAsync<JsonElement>(byName + "&sortDescending=true");
        Assert.Equal(81, descending.GetProperty("courseOfferings")[0].GetProperty("id").GetInt32());
        var secondPage = await client.GetFromJsonAsync<JsonElement>(byName + "&sortDescending=true&page=2");
        Assert.Equal(2, secondPage.GetProperty("page").GetInt32());
        Assert.Equal(1, secondPage.GetProperty("pageSize").GetInt32());
        Assert.Equal(4, secondPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(4, secondPage.GetProperty("totalPages").GetInt32());
        var row = secondPage.GetProperty("courseOfferings")[0];
        Assert.Equal(82, row.GetProperty("id").GetInt32());

        var detail = await client.GetFromJsonAsync<JsonElement>("/api/CourseOfferings/82");
        Assert.False(row.TryGetProperty("enrollmentCounts", out _));
        foreach (var property in row.EnumerateObject())
            Assert.True(JsonElement.DeepEquals(property.Value, detail.GetProperty(property.Name)));
        AssertEnrollmentCounts(detail.GetProperty("enrollmentCounts"), 3, 1, 1, 1);
        Assert.Equal("A", detail.GetProperty("courseCode").GetString());
        Assert.Equal(12, detail.GetProperty("departmentId").GetInt32());
        Assert.Equal("General", detail.GetProperty("departmentName").GetString());
        Assert.Equal(1, detail.GetProperty("activeEnrollmentCount").GetInt32());

        var update = await client.PutAsJsonAsync("/api/CourseOfferings/82",
            new { courseId = 61, teacherId = 52, semesterId = 72 });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.True(JsonElement.DeepEquals(row, await update.Content.ReadFromJsonAsync<JsonElement>()));

        var create = await client.PostAsJsonAsync("/api/CourseOfferings",
            new { courseId = 66, teacherId = 52, semesterId = 72 });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("THEO", created.GetProperty("courseCode").GetString());
        Assert.Equal(12, created.GetProperty("departmentId").GetInt32());
        Assert.Equal("General", created.GetProperty("departmentName").GetString());
        Assert.Equal(0, created.GetProperty("activeEnrollmentCount").GetInt32());
        Assert.False(created.TryGetProperty("enrollmentCounts", out _));
    }

    [Theory]
    [InlineData("%20tEsT%20uSe%20", 81, 82, 83, 85, 86)]
    [InlineData("%20gEnEr%20", 81, 82, 83, 85, 86)]
    [InlineData("%20%20", 81, 82, 83, 84, 85, 86)]
    public async Task OfferingSearchMatchesTeacherFullNameAndOwningDepartment(string term, params int[] expectedIds)
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);
        (await db.Users.FindAsync(36))!.LastName = "Other";
        (await db.Departments.FindAsync(11))!.Name = "Arts";
        await db.SaveChangesAsync();

        var response = await client.GetFromJsonAsync<JsonElement>(
            $"/api/CourseOfferings?searchTerm={term}&sortBy=id");

        Assert.Equal(expectedIds.Length, response.GetProperty("totalCount").GetInt32());
        Assert.Equal(expectedIds, response.GetProperty("courseOfferings").EnumerateArray()
            .Select(offering => offering.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task OfferingProgrammeMembershipCombinesWithScheduledSemesterAndPreservesPagedTotals()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);

        var science = new Curriculum { ProgrammeId = 22 };
        var zoology = new Curriculum { ProgrammeId = 23 };
        db.CurriculumCourses.AddRange(
            new CurriculumCourse { Curriculum = science, CourseId = 61, StudyYear = 1, SemesterPosition = 2, Classification = "Compulsory" },
            new CurriculumCourse { Curriculum = science, CourseId = 62, StudyYear = 1, SemesterPosition = 2, Classification = "Compulsory" },
            new CurriculumCourse { Curriculum = zoology, CourseId = 61, StudyYear = 1, SemesterPosition = 1, Classification = "Elective" });
        db.CourseOfferings.Add(new CourseOffering { Id = 87, CourseId = 66, TeacherId = 52, SemesterId = 73 });
        await db.SaveChangesAsync();

        const string url = "/api/CourseOfferings?semesterId=73&departmentId=12&teacherId=52&searchTerm=gEnEr&sortBy=id";
        var first = await client.GetFromJsonAsync<JsonElement>(url + "&programmeId=22&pageSize=1");
        var second = await client.GetFromJsonAsync<JsonElement>(url + "&programmeId=22&pageSize=1&page=2");
        Assert.Equal(2, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, second.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, second.GetProperty("totalPages").GetInt32());
        Assert.Equal(83, Assert.Single(first.GetProperty("courseOfferings").EnumerateArray()).GetProperty("id").GetInt32());
        Assert.Equal(85, Assert.Single(second.GetProperty("courseOfferings").EnumerateArray()).GetProperty("id").GetInt32());

        var otherProgramme = await client.GetFromJsonAsync<JsonElement>(url + "&programmeId=23");
        Assert.Equal(1, otherProgramme.GetProperty("totalCount").GetInt32());
        Assert.Equal(83, Assert.Single(otherProgramme.GetProperty("courseOfferings").EnumerateArray()).GetProperty("id").GetInt32());

        var unscoped = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(3, unscoped.GetProperty("totalCount").GetInt32());
        Assert.Equal(new[] { 83, 85, 87 }, unscoped.GetProperty("courseOfferings").EnumerateArray()
            .Select(offering => offering.GetProperty("id").GetInt32()));

        foreach (var programmeId in new[] { 21, 999 })
        {
            var empty = await client.GetFromJsonAsync<JsonElement>(url + $"&programmeId={programmeId}");
            Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());
            Assert.Equal(0, empty.GetProperty("totalPages").GetInt32());
            Assert.Empty(empty.GetProperty("courseOfferings").EnumerateArray());
        }
    }

    [Fact]
    public async Task OfferingRosterRetainsAllStatusesAndOverviewCountsOnlyEnrolled()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);

        const string rosterUrl = "/api/Enrollments?courseOfferingId=82&sortBy=studentId";
        var roster = await client.GetFromJsonAsync<JsonElement>(rosterUrl);
        Assert.Equal(3, roster.GetProperty("totalCount").GetInt32());
        var students = roster.GetProperty("enrollments").EnumerateArray().ToArray();
        Assert.Equal(new[] { EnrollmentStatuses.Enrolled, EnrollmentStatuses.Dropped, EnrollmentStatuses.Completed },
            students.Select(row => row.GetProperty("status").GetString()));
        Assert.All(students, row =>
        {
            Assert.Equal(82, row.GetProperty("courseOfferingId").GetInt32());
            Assert.Equal("Test User", row.GetProperty("studentName").GetString());
        });
        var rosterPage = await client.GetFromJsonAsync<JsonElement>(rosterUrl + "&page=2&pageSize=2");
        Assert.Equal(3, rosterPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, rosterPage.GetProperty("totalPages").GetInt32());
        Assert.Single(rosterPage.GetProperty("enrollments").EnumerateArray());

        const string overviewUrl = "/api/CourseOfferings/overview";
        var overview = await client.GetFromJsonAsync<JsonElement>(overviewUrl + "?academicSessionId=91");
        AssertOfferingTotals(overview, 3, 2, 2, 2);
        var departments = overview.GetProperty("breakdown").EnumerateArray().ToArray();
        Assert.Equal(new[] { 11, 12 }, departments.Select(row => row.GetProperty("departmentId").GetInt32()));
        Assert.Equal(new[] { 1, 2 }, departments.Select(row => row.GetProperty("offeringCount").GetInt32()));
        Assert.Equal(new[] { 0, 2 }, departments.Select(row => row.GetProperty("activeEnrollmentCount").GetInt32()));

        var scoped = await client.GetFromJsonAsync<JsonElement>(
            overviewUrl + "?academicSessionId=91&semesterId=72&departmentId=12");
        Assert.Equal(72, scoped.GetProperty("scope").GetProperty("semesterId").GetInt32());
        AssertOfferingTotals(scoped, 1, 1, 1, 1);
        var empty = await client.GetFromJsonAsync<JsonElement>(
            overviewUrl + "?academicSessionId=92&semesterId=72&departmentId=12");
        AssertOfferingTotals(empty, 0, 0, 0, 0);
        Assert.Empty(empty.GetProperty("breakdown").EnumerateArray());
    }

    [Theory]
    [InlineData("/api/CourseOfferings?departmentId=0")]
    [InlineData("/api/CourseOfferings?teacherId=0")]
    [InlineData("/api/CourseOfferings?programmeId=0")]
    [InlineData("/api/CourseOfferings?programmeId=abc")]
    [InlineData("/api/CourseOfferings/overview?semesterId=0")]
    [InlineData("/api/Enrollments?courseOfferingId=0")]
    public async Task OfferingReadsRequireSchoolAdminAndValidatePositiveIds(string url)
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        var invalid = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var problem = await invalid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Object, problem.GetProperty("errors").ValueKind);
    }

    [Fact]
    public async Task EnrollmentFiltersCombineBeforePagingAndKeepLiteralSearch()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);
        var studentUser = (await db.Users.FindAsync(31))!;
        studentUser.FirstName = "Ada";
        studentUser.LastName = "Okafor";
        (await db.Students.FindAsync(41))!.MatricNumber = "ADA%_[001";
        await db.SaveChangesAsync();

        const string roster = "/api/Enrollments?courseOfferingId=82";
        await AssertSchoolAdminReadAsync(client, roster);
        var first = await client.GetFromJsonAsync<JsonElement>(roster + "&pageSize=1");
        var second = await client.GetFromJsonAsync<JsonElement>(roster + "&pageSize=1&page=2");
        Assert.Equal(3, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, second.GetProperty("totalCount").GetInt32());
        Assert.True(first.GetProperty("enrollments")[0].GetProperty("id").GetInt32()
            < second.GetProperty("enrollments")[0].GetProperty("id").GetInt32());

        const string combined = roster + "&semesterId=72&status=%20eNrOlLeD%20";
        foreach (var term in new[] { "  aDa   oK ", "Okaf", "AD", "%_[" })
        {
            var page = await client.GetFromJsonAsync<JsonElement>(combined + "&searchTerm=" + Uri.EscapeDataString(term));
            Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(41, page.GetProperty("enrollments")[0].GetProperty("studentId").GetInt32());
        }

        foreach (var filter in new[] { "&semesterId=71", "&searchTerm=missing", "&searchTerm=%25%25", "&courseOfferingId=84&status=Dropped" })
        {
            var url = filter.StartsWith("&courseOfferingId", StringComparison.Ordinal)
                ? "/api/Enrollments?" + filter[1..]
                : roster + filter;
            var empty = await client.GetFromJsonAsync<JsonElement>(url);
            Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());
            Assert.Equal(0, empty.GetProperty("totalPages").GetInt32());
            Assert.Empty(empty.GetProperty("enrollments").EnumerateArray());
        }

        foreach (var filter in new[] { "status=", "status=%20", "status=1", "status=Pending", "semesterId=0",
            "semesterId=x", "searchTerm=" + new string('x', 101) })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(roster + "&" + filter)).StatusCode);
    }

    [Fact]
    public async Task StudentMineKeepsItsOwnEnrollmentScopeAndResponse()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        await SeedOfferingReadsAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());
        client.DefaultRequestHeaders.Add("X-Test-Role", "Student");
        client.DefaultRequestHeaders.Add("X-Test-UserId", "31");

        var mine = await client.GetFromJsonAsync<JsonElement>("/api/Enrollments/mine?status=Dropped&semesterId=999");
        Assert.Equal(3, mine.GetProperty("totalCount").GetInt32());
        Assert.All(mine.GetProperty("enrollments").EnumerateArray(), row =>
        {
            Assert.Equal(41, row.GetProperty("studentId").GetInt32());
            Assert.False(row.TryGetProperty("studentName", out _));
        });
        var id = mine.GetProperty("enrollments")[0].GetProperty("id").GetInt32();
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/Enrollments/mine/{id}");
        Assert.Equal(41, detail.GetProperty("studentId").GetInt32());
        Assert.False(detail.TryGetProperty("studentName", out _));
    }

    [Fact]
    public async Task EnrollmentOverviewAndOfferingHeaderShareCountsIncludingZeroAndUnknownStatuses()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);
        db.Semesters.Add(new Semester { Id = 74, Name = "Second", AcademicSessionId = 92 });
        db.Enrollments.Add(new Enrollment { StudentId = 43, CourseOfferingId = 83, Status = "Legacy" });
        (await db.Enrollments.SingleAsync(row => row.CourseOfferingId == 82 && row.StudentId == 41)).Status = "enrolled";
        await db.SaveChangesAsync();

        const string overview = "/api/Enrollments/overview";
        const string header = "/api/CourseOfferings/82";
        await AssertSchoolAdminReadAsync(client, overview + "?semesterId=72");
        client.DefaultRequestHeaders.Remove("X-Test-Role");
        await AssertSchoolAdminReadAsync(client, header);

        var semester = await client.GetFromJsonAsync<JsonElement>(overview + "?semesterId=72");
        Assert.Equal(72, semester.GetProperty("scope").GetProperty("semesterId").GetInt32());
        var breakdown = semester.GetProperty("breakdown").EnumerateArray().ToArray();
        Assert.Equal(new[] { 82, 84 }, breakdown.Select(row => row.GetProperty("courseOfferingId").GetInt32()));
        AssertEnrollmentCounts(semester.GetProperty("totals"), 3, 1, 1, 1);
        AssertEnrollmentCounts(breakdown[0], 3, 1, 1, 1);
        AssertEnrollmentCounts(breakdown[1], 0, 0, 0, 0);

        foreach (var query in new[] { "", "&page=2", "&status=Enrolled", "&status=Dropped", "&status=Completed" })
        {
            var roster = await client.GetFromJsonAsync<JsonElement>("/api/Enrollments?courseOfferingId=82&pageSize=1" + query);
            Assert.Equal(query.Contains("status=", StringComparison.Ordinal) ? 1 : 3, roster.GetProperty("totalCount").GetInt32());
            var offering = await client.GetFromJsonAsync<JsonElement>(header);
            Assert.Equal(1, offering.GetProperty("activeEnrollmentCount").GetInt32());
            AssertEnrollmentCounts(offering.GetProperty("enrollmentCounts"), 3, 1, 1, 1);
        }

        var emptyOffering = await client.GetFromJsonAsync<JsonElement>("/api/CourseOfferings/84");
        AssertEnrollmentCounts(emptyOffering.GetProperty("enrollmentCounts"), 0, 0, 0, 0);
        var legacy = await client.GetFromJsonAsync<JsonElement>(overview + "?semesterId=73");
        AssertEnrollmentCounts(legacy.GetProperty("totals"), 2, 1, 0, 0);
        var emptySemester = await client.GetFromJsonAsync<JsonElement>(overview + "?semesterId=74");
        AssertEnrollmentCounts(emptySemester.GetProperty("totals"), 0, 0, 0, 0);
        Assert.Empty(emptySemester.GetProperty("breakdown").EnumerateArray());

        var list = await client.GetFromJsonAsync<JsonElement>("/api/CourseOfferings?semesterId=72");
        Assert.All(list.GetProperty("courseOfferings").EnumerateArray(),
            offering => Assert.False(offering.TryGetProperty("enrollmentCounts", out _)));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/CourseOfferings/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(overview + "?semesterId=999")).StatusCode);
        foreach (var query in new[] { "", "?semesterId=0", "?semesterId=-1", "?semesterId=abc" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(overview + query)).StatusCode);
    }

    private static void AssertEnrollmentCounts(JsonElement counts, int total, int enrolled, int dropped, int completed)
    {
        Assert.Equal(total, counts.GetProperty("totalCount").GetInt32());
        Assert.Equal(enrolled, counts.GetProperty("enrolledCount").GetInt32());
        Assert.Equal(dropped, counts.GetProperty("droppedCount").GetInt32());
        Assert.Equal(completed, counts.GetProperty("completedCount").GetInt32());
    }

    private static void AssertOfferingTotals(JsonElement overview, int offerings, int courses, int teachers, int enrollments)
    {
        var totals = overview.GetProperty("totals");
        Assert.Equal(offerings, totals.GetProperty("offeringCount").GetInt32());
        Assert.Equal(courses, totals.GetProperty("distinctCourseCount").GetInt32());
        Assert.Equal(teachers, totals.GetProperty("distinctTeacherCount").GetInt32());
        Assert.Equal(enrollments, totals.GetProperty("activeEnrollmentCount").GetInt32());
    }

    [Fact]
    public async Task StudentOverviewCountsFullScopeAndValidatesTheSelectedHierarchy()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var (science, emptyFaculty) = await SeedAsync(db);
        (await db.Students.FindAsync(41))!.Level = 100;
        (await db.Students.FindAsync(42))!.Level = 200;
        (await db.Students.FindAsync(43))!.Level = 100;
        (await db.Programmes.FindAsync(22))!.DegreeType = "B.Sc.";
        await db.SaveChangesAsync();

        const string path = "/api/Students/overview";
        await AssertSchoolAdminReadAsync(client, path);
        var all = (await client.GetFromJsonAsync<StudentOverviewResponse>(path + "?pageSize=1"))!;
        Assert.Null(all.Scope.FacultyId);
        Assert.Equal(new StudentOverviewTotals(3, 1, 2), all.Totals);
        Assert.Equal([new StudentOverviewLevel(100, 2), new StudentOverviewLevel(200, 1)], all.Breakdown.ByLevel);
        Assert.Equal(2, all.Breakdown.ByProgramme.Count);

        var filtered = (await client.GetFromJsonAsync<StudentOverviewResponse>(
            path + $"?facultyId={science}&departmentId=12&programmeId=22"))!;
        Assert.Equal(new StudentOverviewScope(science, "Science", 12, "General", 22, "Science"), filtered.Scope);
        Assert.Equal(new StudentOverviewTotals(2, 1, 1), filtered.Totals);
        Assert.All(filtered.Breakdown.ByLevel, row => Assert.Equal(1, row.StudentCount));
        Assert.Equal(new StudentOverviewProgramme(22, "Science", "B.Sc.", 2), Assert.Single(filtered.Breakdown.ByProgramme));

        foreach (var query in new[] { $"?facultyId={emptyFaculty}", "?programmeId=23" })
        {
            var empty = (await client.GetFromJsonAsync<StudentOverviewResponse>(path + query))!;
            Assert.Equal(new StudentOverviewTotals(0, 0, 0), empty.Totals);
            Assert.Empty(empty.Breakdown.ByLevel);
            Assert.Empty(empty.Breakdown.ByProgramme);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + $"?facultyId={science}&departmentId=11")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?departmentId=12&programmeId=21")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + $"?facultyId={science}&programmeId=21")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path + "?programmeId=999")).StatusCode);
    }

    [Fact]
    public async Task TeacherOverviewCountsAllPeriodsByTeacherDepartment()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var (science, emptyFaculty) = await SeedAsync(db);
        await SeedCourseScheduleAsync(db);
        (await db.CourseOfferings.FindAsync(84))!.TeacherId = 52;
        (await db.Users.FindAsync(34))!.IsActive = false;
        await db.SaveChangesAsync();

        const string path = "/api/Teachers/overview";
        await AssertSchoolAdminReadAsync(client, path);
        var all = (await client.GetFromJsonAsync<TeacherOverviewResponse>(path + "?pageSize=1"))!;
        Assert.Null(all.Scope.FacultyId);
        Assert.Equal(new TeacherOverviewTotals(3, 1, 1), all.Totals);
        Assert.Equal("allAcademicPeriods", all.OfferingPeriod);
        Assert.Equal(2, all.Breakdown.Count);
        Assert.Equal(new TeacherOverviewDepartment(11, "General", 1, 0), all.Breakdown[0]);
        Assert.Equal(new TeacherOverviewDepartment(12, "General", 2, 6), all.Breakdown[1]);

        var filtered = (await client.GetFromJsonAsync<TeacherOverviewResponse>(
            path + $"?facultyId={science}&departmentId=12"))!;
        Assert.Equal(new TeacherOverviewScope(science, "Science", 12, "General"), filtered.Scope);
        Assert.Equal(new TeacherOverviewTotals(2, 0, 1), filtered.Totals);
        Assert.Equal(all.Breakdown[1], Assert.Single(filtered.Breakdown));

        foreach (var query in new[] { $"?facultyId={emptyFaculty}", "?departmentId=13" })
        {
            var empty = (await client.GetFromJsonAsync<TeacherOverviewResponse>(path + query))!;
            Assert.Equal(new TeacherOverviewTotals(0, 0, 0), empty.Totals);
            Assert.Empty(empty.Breakdown);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + $"?facultyId={science}&departmentId=11")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?departmentId=0")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path + "?departmentId=999")).StatusCode);
    }

    [Fact]
    public async Task StudentEnrollmentHistoryFiltersBeforePagingAndRetainsEveryStatus()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);
        db.Enrollments.Add(new Enrollment
        {
            StudentId = 41, CourseOfferingId = 84, Status = EnrollmentStatuses.Completed,
            EnrollmentDate = new DateTime(2026, 2, 2)
        });
        var earlier = await db.Enrollments.SingleAsync(item => item.StudentId == 41 && item.CourseOfferingId == 82);
        earlier.Status = EnrollmentStatuses.Dropped;
        earlier.EnrollmentDate = new DateTime(2026, 2, 1);
        await db.SaveChangesAsync();

        const string path = "/api/Students/41/enrollments";
        await AssertSchoolAdminReadAsync(client, path);
        var filtered = path + "?academicSessionId=91&semesterId=72&pageSize=1";
        var first = await client.GetFromJsonAsync<JsonElement>(filtered);
        Assert.Equal(2, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, first.GetProperty("totalPages").GetInt32());
        var row = Assert.Single(first.GetProperty("enrollments").EnumerateArray());
        Assert.Equal(41, row.GetProperty("studentId").GetInt32());
        Assert.Equal(64, row.GetProperty("courseId").GetInt32());
        Assert.Equal("LAB4", row.GetProperty("courseCode").GetString());
        Assert.Equal("Arts Lab", row.GetProperty("courseName").GetString());
        Assert.Equal(84, row.GetProperty("courseOfferingId").GetInt32());
        Assert.Equal(91, row.GetProperty("academicSessionId").GetInt32());
        Assert.Equal("2025/2026", row.GetProperty("academicSessionName").GetString());
        Assert.Equal(72, row.GetProperty("semesterId").GetInt32());
        Assert.Equal("Second", row.GetProperty("semesterName").GetString());
        Assert.Equal(EnrollmentStatuses.Completed, row.GetProperty("status").GetString());
        var second = await client.GetFromJsonAsync<JsonElement>(filtered + "&page=2");
        Assert.Equal(EnrollmentStatuses.Dropped, Assert.Single(second.GetProperty("enrollments").EnumerateArray())
            .GetProperty("status").GetString());
        var unfiltered = await client.GetFromJsonAsync<JsonElement>(path);
        Assert.Contains(unfiltered.GetProperty("enrollments").EnumerateArray(),
            item => item.GetProperty("status").GetString() == EnrollmentStatuses.Enrolled);
        var empty = await client.GetFromJsonAsync<JsonElement>(path + "?academicSessionId=92&semesterId=72");
        Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());
        Assert.Empty(empty.GetProperty("enrollments").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Students/999/enrollments")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?semesterId=0")).StatusCode);
    }

    [Fact]
    public async Task StudentAttendanceHistoryReturnsFilteredStatusCountsAcrossPages()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        await SeedOfferingReadsAsync(db);
        var start = new DateTime(2026, 2, 1, 9, 0, 0, DateTimeKind.Utc);
        void AddMark(int id, int offeringId, int studentId, string status)
        {
            db.Attendances.Add(new Attendance
            {
                StudentId = studentId, Status = status,
                ClassSession = new ClassSession
                {
                    Id = id, CourseOfferingId = offeringId, Topic = $"Topic {id}",
                    StartTime = start.AddDays(id), EndTime = start.AddDays(id).AddHours(1)
                }
            });
        }
        AddMark(1, 82, 41, "Present");
        AddMark(2, 82, 41, "Absent");
        AddMark(3, 82, 41, "Late");
        AddMark(4, 81, 41, "Absent");
        AddMark(5, 84, 41, "Absent");
        AddMark(6, 82, 42, "Absent");
        AddMark(7, 83, 41, "Absent");
        await db.SaveChangesAsync();

        const string path = "/api/Students/41/attendance";
        await AssertSchoolAdminReadAsync(client, path);
        var filtered = path + "?academicSessionId=91&semesterId=72&courseId=61&pageSize=1";
        var first = await client.GetFromJsonAsync<JsonElement>(filtered);
        Assert.Equal(3, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, first.GetProperty("totalPages").GetInt32());
        var row = Assert.Single(first.GetProperty("attendances").EnumerateArray());
        Assert.Equal(41, row.GetProperty("studentId").GetInt32());
        Assert.Equal(3, row.GetProperty("classSessionId").GetInt32());
        Assert.Equal("Topic 3", row.GetProperty("classTopic").GetString());
        Assert.Equal(start.AddDays(3), row.GetProperty("classStartTime").GetDateTime());
        Assert.Equal(61, row.GetProperty("courseId").GetInt32());
        Assert.Equal("A", row.GetProperty("courseCode").GetString());
        Assert.Equal("Science Lab", row.GetProperty("courseName").GetString());
        Assert.Equal("Late", row.GetProperty("status").GetString());
        var counts = first.GetProperty("statusCounts");
        Assert.All(new[] { "present", "absent", "late" }, status => Assert.Equal(1, counts.GetProperty(status).GetInt32()));
        var second = await client.GetFromJsonAsync<JsonElement>(filtered + "&page=2");
        Assert.Equal("Absent", Assert.Single(second.GetProperty("attendances").EnumerateArray()).GetProperty("status").GetString());
        Assert.Equal(counts.GetRawText(), second.GetProperty("statusCounts").GetRawText());
        var empty = await client.GetFromJsonAsync<JsonElement>("/api/Students/43/attendance");
        Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());
        Assert.Empty(empty.GetProperty("attendances").EnumerateArray());
        Assert.All(empty.GetProperty("statusCounts").EnumerateObject(), status => Assert.Equal(0, status.Value.GetInt32()));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Students/999/attendance")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?courseId=0")).StatusCode);
    }

    private static async Task AssertSchoolAdminReadAsync(HttpClient client, string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        foreach (var role in new[] { "Student", "Teacher" })
        {
            client.DefaultRequestHeaders.Add("X-Test-Role", role);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
            client.DefaultRequestHeaders.Remove("X-Test-Role");
        }
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
    }

    private static async Task SeedOfferingReadsAsync(SchoolDbContext db)
    {
        await SeedAsync(db);
        await SeedCourseScheduleAsync(db);
        db.Enrollments.AddRange(
            new Enrollment { StudentId = 41, CourseOfferingId = 81, Status = EnrollmentStatuses.Enrolled },
            new Enrollment { StudentId = 41, CourseOfferingId = 82, Status = EnrollmentStatuses.Enrolled },
            new Enrollment { StudentId = 42, CourseOfferingId = 82, Status = EnrollmentStatuses.Dropped },
            new Enrollment { StudentId = 43, CourseOfferingId = 82, Status = EnrollmentStatuses.Completed },
            new Enrollment { StudentId = 41, CourseOfferingId = 83, Status = EnrollmentStatuses.Enrolled });
        await db.SaveChangesAsync();
    }

    private static async Task SeedCourseScheduleAsync(SchoolDbContext db)
    {
        db.Courses.AddRange(
            new Course { Id = 61, Name = "Science Lab", Code = "A", DepartmentId = 12, CreditUnits = 3 },
            new Course { Id = 62, Name = "Science II", Code = "LAB2", DepartmentId = 12, CreditUnits = 3 },
            new Course { Id = 63, Name = "Zoology Lab", Code = "LAB3", DepartmentId = 13, CreditUnits = 3 },
            new Course { Id = 64, Name = "Arts Lab", Code = "LAB4", DepartmentId = 11, CreditUnits = 4 },
            new Course { Id = 65, Name = "Lecture", Code = "LECT", DepartmentId = 11, CreditUnits = 1 },
            new Course { Id = 66, Name = "Theory", Code = "THEO", DepartmentId = 12, CreditUnits = 1 });
        db.AcademicSessions.AddRange(
            new AcademicSession { Id = 90, Name = "2024/2025" },
            new AcademicSession { Id = 91, Name = "2025/2026" },
            new AcademicSession { Id = 92, Name = "2026/2027" });
        db.Semesters.AddRange(
            new Semester { Id = 70, Name = "First", StartDate = new DateTime(2024, 9, 1), AcademicSessionId = 90 },
            new Semester { Id = 71, Name = "First", StartDate = new DateTime(2025, 9, 1), AcademicSessionId = 91 },
            new Semester { Id = 72, Name = "Second", StartDate = new DateTime(2026, 2, 1), AcademicSessionId = 91 },
            new Semester { Id = 73, Name = "First", StartDate = new DateTime(2026, 9, 1), AcademicSessionId = 92 });
        db.CourseOfferings.AddRange(
            new CourseOffering { Id = 81, CourseId = 61, TeacherId = 52, SemesterId = 71 },
            new CourseOffering { Id = 82, CourseId = 61, TeacherId = 52, SemesterId = 72 },
            new CourseOffering { Id = 83, CourseId = 61, TeacherId = 52, SemesterId = 73 },
            new CourseOffering { Id = 84, CourseId = 64, TeacherId = 53, SemesterId = 72 },
            new CourseOffering { Id = 85, CourseId = 62, TeacherId = 52, SemesterId = 73 },
            new CourseOffering { Id = 86, CourseId = 61, TeacherId = 52, SemesterId = 70 });
        await db.SaveChangesAsync();
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> CreateApp()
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

    private static async Task<(int Science, int Empty)> SeedAsync(SchoolDbContext db)
    {
        var science = new Faculty { Name = "Science", Code = "SCI" };
        var arts = new Faculty { Name = "Arts", Code = "ART" };
        var empty = new Faculty { Name = "Empty", Code = "EMP" };
        db.Faculties.AddRange(science, arts, empty);
        db.Departments.AddRange(
            new Department { Id = 11, Name = "General", Code = "AR-GEN", Faculty = arts },
            new Department { Id = 12, Name = "General", Code = "SC-GEN", Faculty = science },
            new Department { Id = 13, Name = "Zoology", Code = "ZOO", Faculty = science });
        db.Programmes.AddRange(
            new Programme { Id = 21, Name = "Arts", Code = "PA", DepartmentId = 11 },
            new Programme { Id = 22, Name = "Science", Code = "PS", DepartmentId = 12 },
            new Programme { Id = 23, Name = "Zoology", Code = "PZ", DepartmentId = 13 });
        foreach (var id in new[] { 31, 32, 33, 34, 35, 36 })
            db.Users.Add(new User
            {
                Id = id, FirstName = "Test", LastName = "User", Email = $"{id}@example.invalid",
                PasswordHash = "fixture", PhoneNumber = "000", IsActive = id % 2 == 0
            });
        db.Students.AddRange(
            new Student { Id = 41, UserId = 31, ProgrammeId = 22, MatricNumber = "001" },
            new Student { Id = 42, UserId = 32, ProgrammeId = 22, MatricNumber = "002" },
            new Student { Id = 43, UserId = 35, ProgrammeId = 21, MatricNumber = "003" });
        db.Teachers.AddRange(
            new Teacher { Id = 51, UserId = 33, DepartmentId = 12 },
            new Teacher { Id = 52, UserId = 34, DepartmentId = 12 },
            new Teacher { Id = 53, UserId = 36, DepartmentId = 11 });
        await db.SaveChangesAsync();
        return (science.Id, empty.Id);
    }
}
