using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SchoolManagementASPBackend.Tests;

public class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Test-Role"].FirstOrDefault();
        var permission = Request.Headers["X-Test-Permission"].FirstOrDefault();

        if (string.IsNullOrEmpty(role))
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Missing test authentication."));
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Role, role)
        };

        if (!string.IsNullOrEmpty(permission))
        {
            claims.Add(
                new Claim("permission", permission));
        }

        if (Request.Headers.TryGetValue("X-Test-UserId", out var userId))
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));

        var identity = new ClaimsIdentity(
            claims,
            Scheme.Name);

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal,
            Scheme.Name);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }


}