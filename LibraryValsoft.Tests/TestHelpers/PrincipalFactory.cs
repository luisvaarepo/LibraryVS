using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace LibraryValsoft.Tests.TestHelpers;

internal static class PrincipalFactory
{
    public static ClaimsPrincipal Create(string? userId = "user-1", string? userName = "user@test.local", params string[] roles)
    {
        var claims = new List<Claim>();

        if (!string.IsNullOrWhiteSpace(userId))
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        if (!string.IsNullOrWhiteSpace(userName))
        {
            claims.Add(new Claim(ClaimTypes.Name, userName));
        }

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    public static DefaultHttpContext CreateHttpContext(string? userId = "user-1", string? userName = "user@test.local", params string[] roles)
    {
        return new DefaultHttpContext
        {
            User = Create(userId, userName, roles)
        };
    }
}
