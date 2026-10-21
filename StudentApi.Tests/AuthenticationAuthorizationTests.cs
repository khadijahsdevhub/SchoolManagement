using System.Net;
using System.Net.Http.Json;

namespace SchoolManagementASPBackend.Tests;

public class AuthenticationAuthorizationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthenticationAuthorizationTests(
        CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetStudentById_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/Students/16");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetStudentById_WithInvalidToken_ReturnsUnauthorized()
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/Students/16");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                "abc.def.xyz");

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateStudent_WithoutRequiredPermission_ReturnsForbidden()
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/Students")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new
            {
                UserId = 10,
                ProgrammeId = 1,
                AdmissionYear = DateTime.UtcNow.Year,
                Level = 100
            })
        };

        request.Headers.Add("X-Test-Role", "User");

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetStudentById_WithRequiredPermission_ReturnsOk()
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/Students/16");

        request.Headers.Add("X-Test-Role", "User");
        request.Headers.Add(
            "X-Test-Permission",
            "students:manage");

        var response = await _client.SendAsync(request);

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK but received {(int)response.StatusCode}.\nResponse body:\n{body}");
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        var request = new
        {
            Email = $"nonexistent_{Guid.NewGuid():N}@test.com",
            Password = "WrongPassword123!"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/login",
            request);

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized,
            $"Expected 401 but received {(int)response.StatusCode}.\n{body}");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);


    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsConflict()
    {
        var request = new
        {
            Email = "testuser@example.com",
            Password = "Password123!"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }
}