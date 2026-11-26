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
