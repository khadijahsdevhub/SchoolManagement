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
