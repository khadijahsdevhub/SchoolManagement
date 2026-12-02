using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Tests;

public sealed class CurriculumOfferingSqlServerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string ConnectionVariable = "SCHOOLMS_TEST_SQLSERVER";
    [SqlServerFact]
    public async Task ConcurrentBatchesForSharedCurriculumCourseRollBackTheLosingBatch()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            InitialCatalog = $"SchoolManagementOfferingTest_{Guid.NewGuid():N}"
        };
        var barrier = new OfferingSaveBarrier();
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<SchoolDbContext>>();
                services.AddDbContext<SchoolDbContext>(options => options.UseSqlServer(connection.ConnectionString)
                    .AddInterceptors(barrier));
            });
        });
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "SchoolAdmin");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261126141152_AddProgrammeCurriculum");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO [AcademicSessions] ([Name], [StartDate], [EndDate])
                VALUES (N'2025/2026', '2025-09-01', '2026-07-31');

                INSERT INTO [Semesters] ([AcademicSessionId], [Name], [StartDate], [EndDate], [EnrollmentStartDate], [EnrollmentEndDate])
                SELECT [Id], term.[Name], '2025-09-01', '2026-07-31', '2025-09-01', '2025-09-15'
                FROM [AcademicSessions]
                CROSS JOIN (VALUES (N' first semester '), (N'Second Semester'), (N'Summer Term')) AS term([Name])
                WHERE [AcademicSessions].[Name] = N'2025/2026';
                """);
            await migrator.MigrateAsync();
            var backfilled = await db.Semesters.AsNoTracking().OrderBy(semester => semester.Name)
                .Select(semester => semester.SemesterPosition).ToArrayAsync();
            Assert.Equal(new int?[] { 1, 2, null }, backfilled);

            var faculty = new Faculty { Name = "Science", Code = "SCI" };
            var computing = new Department { Name = "Computing", Code = "CMP", Faculty = faculty };
            var statistics = new Department { Name = "Statistics", Code = "STA", Faculty = faculty };
            var first = new Programme { Name = "Computing", Code = "BCMP", Department = computing,
                StudyType = "Undergraduate", DegreeType = "B.Sc.", DurationInYears = 4 };
            var second = new Programme { Name = "Information Science", Code = "BINF", Department = computing,
                StudyType = "Undergraduate", DegreeType = "B.Sc.", DurationInYears = 4 };
            var shared = new Course { Name = "Probability", Code = "STA201", Department = statistics, CreditUnits = 3 };
            var firstOnly = new Course { Name = "Modelling", Code = "STA202", Department = statistics, CreditUnits = 3 };
            var secondOnly = new Course { Name = "Inference", Code = "STA203", Department = statistics, CreditUnits = 3 };
            var instructor = new Teacher { Department = statistics,
                User = new User { FirstName = "Ada", LastName = "Okafor", Email = "ada@example.invalid" } };
            var semester = new Semester { Name = "Autumn", SemesterPosition = 1,
                AcademicSession = new AcademicSession { Name = "2027/2028" } };
            db.AddRange(first, second, shared, firstOnly, secondOnly, instructor, semester);
            await db.SaveChangesAsync();

            static object Placement(int courseId) => new { courseId, classification = "Compulsory" };
            static object Assignments(params int[] ids) => new { level = 200, semesterPosition = 1, courses = ids.Select(Placement) };
            var firstAssignments = $"/api/Programmes/{first.Id}/curriculum/assignments";
            var single = await client.PostAsJsonAsync(firstAssignments,
                new { courseId = shared.Id, classification = "Elective", level = 200, semesterPosition = 1 });
            Assert.Equal(HttpStatusCode.Created, single.StatusCode);
            var assignmentId = (await single.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("assignmentId").GetInt32();
            Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{firstAssignments}/{assignmentId}",
                new { courseId = shared.Id, classification = "Compulsory", level = 200, semesterPosition = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
                firstAssignments + "/bulk", Assignments(firstOnly.Id))).StatusCode);
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
                $"/api/Programmes/{second.Id}/curriculum/assignments/bulk", Assignments(shared.Id, secondOnly.Id))).StatusCode);

            var catalogue = await client.GetFromJsonAsync<JsonElement>(
                $"/api/Courses?departmentIds={statistics.Id}&departmentIds={computing.Id}&departmentIds={statistics.Id}&searchTerm=tIsTi&sortBy=code&page=2&pageSize=1");
            Assert.Equal(3, catalogue.GetProperty("totalCount").GetInt32());
            Assert.Equal(firstOnly.Id, catalogue.GetProperty("courses")[0].GetProperty("id").GetInt32());

            object Batch(Programme programme, Course extra) => new
            {
                programmeId = programme.Id,
                semesterId = semester.Id,
                semesterPosition = 1,
                level = 200,
                courses = new[]
                {
                    new { courseId = extra.Id, teacherId = instructor.Id },
                    new { courseId = shared.Id, teacherId = instructor.Id }
                }
            };
            const string bulk = "/api/CourseOfferings/bulk";
            var wrongPosition = await client.GetAsync(
                $"/api/CourseOfferings/curriculum?programmeId={first.Id}&semesterId={semester.Id}&level=200&semesterPosition=2");
            Assert.Equal(HttpStatusCode.BadRequest, wrongPosition.StatusCode);
            var rejected = await client.PostAsJsonAsync(bulk, new
            {
                programmeId = first.Id, semesterId = semester.Id, level = 200, semesterPosition = 2,
                courses = new[] { new { courseId = shared.Id, teacherId = instructor.Id } }
            });
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.False(await db.CourseOfferings.AnyAsync());
            var responses = await Task.WhenAll(client.PostAsJsonAsync(bulk, Batch(first, firstOnly)),
                client.PostAsJsonAsync(bulk, Batch(second, secondOnly)));
            var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(shared.Id, Assert.Single(problem.GetProperty("courseIds").EnumerateArray()).GetInt32());

            var stored = await db.CourseOfferings.AsNoTracking().ToListAsync();
            Assert.Equal(2, stored.Count);
            var sharedOffering = Assert.Single(stored, offering => offering.CourseId == shared.Id);
            var firstWon = responses[0].StatusCode == HttpStatusCode.Created;
            Assert.Equal(firstWon ? firstOnly.Id : secondOnly.Id,
                Assert.Single(stored, offering => offering.CourseId != shared.Id).CourseId);
            var otherProgramme = firstWon ? second : first;
            var read = await client.GetFromJsonAsync<JsonElement>(
                $"/api/CourseOfferings/curriculum?programmeId={otherProgramme.Id}&semesterId={semester.Id}&level=200&semesterPosition=1");
            var row = Assert.Single(read.GetProperty("courses").EnumerateArray(),
                item => item.GetProperty("courseId").GetInt32() == shared.Id);
            Assert.Equal(sharedOffering.Id, row.GetProperty("offeringId").GetInt32());
            Assert.Equal("Ada Okafor", row.GetProperty("teacherName").GetString());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
                Skip = "Set SCHOOLMS_TEST_SQLSERVER to enable the isolated SQL Server test.";
        }
    }

    private sealed class OfferingSaveBarrier : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrived;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<CourseOffering>().Any(entry => entry.State == EntityState.Added))
            {
                if (Interlocked.Increment(ref arrived) == 2)
                    bothReady.TrySetResult();
                await bothReady.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
            }
            return result;
        }
    }
}
