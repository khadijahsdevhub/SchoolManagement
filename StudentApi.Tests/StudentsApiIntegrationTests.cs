using Microsoft.Data.SqlClient;
using System.Net;
using Xunit.Abstractions;

namespace SchoolManagementASPBackend.Tests
{


    public class StudentsApiIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly ITestOutputHelper _output;
        private readonly HttpClient _client;
        public StudentsApiIntegrationTests(CustomWebApplicationFactory factory, ITestOutputHelper output)
        {
            _output = output;
            _client = factory.CreateClient();
        }


        [Fact]
        public async Task GetStudentById_ExistingStudent_ReturnsOk()
        {
            var studentId = await CreateTestStudentAsync();

            var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/Students/{studentId}");

            request.Headers.Add("X-Test-Role", "User");
            request.Headers.Add(
                "X-Test-Permission",
                "students:manage");

            var response = await _client.SendAsync(request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);
        }

        private async Task<int> CreateTestStudentAsync()
        {
            var connectionString =
                "Server=(localdb)\\MSSQLLocalDB;Database=SchoolManagementTestDB;Trusted_Connection=True;TrustServerCertificate=True;";

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            const string sql = """
        INSERT INTO Students (Name, Score, Email, DepartmentId)
        OUTPUT INSERTED.Id
        VALUES ('Integration Test Student', 85, 'integration@test.com', 1);
        """;

            await using var command =
                new SqlCommand(sql, connection);

            var result = await command.ExecuteScalarAsync();

            return Convert.ToInt32(result);
        }


        private async Task DeleteTestStudentAsync(int studentId)
        {
            var connectionString =
                "Server=(localdb)\\MSSQLLocalDB;Database=SchoolManagementTestDB;Trusted_Connection=True;TrustServerCertificate=True;";

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            const string sql = """
        DELETE FROM Students
        WHERE Id = @Id;
        """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Id", studentId);

            await command.ExecuteNonQueryAsync();
        }
    }
}
