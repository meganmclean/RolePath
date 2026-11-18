using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RolePath.Api.Tests.Infrastructure;

internal static class TestTokenGenerator
{
    public static string Generate(SigningCredentials signingCredentials, string? userId = "test-user-123", string issuer = "RolePath.Web", string audience = "RolePath.Api", DateTime? expires = null)
    {
        var now = DateTime.UtcNow;

        var descriptor = new SecurityTokenDescriptor()
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(
                userId is null
                    ? []
                    : [new Claim("sub", userId)]),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires ?? now.AddMinutes(5),
            SigningCredentials = signingCredentials
        };
        
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}