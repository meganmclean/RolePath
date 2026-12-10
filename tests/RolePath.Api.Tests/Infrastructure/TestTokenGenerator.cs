using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RolePath.Application.Common.Time;

namespace RolePath.Api.Tests.Infrastructure;

internal static class TestTokenGenerator
{
    public static string Generate(SigningCredentials signingCredentials, string? userId = "test-user-123",
        string issuer = "RolePath.Web", string audience = "RolePath.Api", DateTime? expires = null,
        string? timeZoneId = null)
    {
        var claims = new List<Claim>();

        if (userId is not null)
            claims.Add(new Claim("sub", userId));

        if (timeZoneId is not null)
            claims.Add(new Claim(UserTimeZones.ClaimType, timeZoneId));
        
        var now = DateTime.UtcNow;

        var descriptor = new SecurityTokenDescriptor()
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires ?? now.AddMinutes(5),
            SigningCredentials = signingCredentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}