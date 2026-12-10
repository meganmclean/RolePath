using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RolePath.Application.Common.Time;
using RolePath.Web.Configuration;

namespace RolePath.Web.Authentication;

public sealed class DelegatedTokenService : IDelegatedTokenService
{
    private readonly JwtOptions _jwtOptions;
    private readonly SigningCredentials _signingCredentials;

    public DelegatedTokenService(IOptions<JwtOptions> options, SigningCredentials signingCredentials)
    {
        _jwtOptions = options.Value;
        _signingCredentials = signingCredentials;
    }

    public string GenerateToken(string userId, string? timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var now = DateTime.UtcNow;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(timeZoneId))
            claims.Add(new Claim(UserTimeZones.ClaimType, timeZoneId));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_jwtOptions.LifetimeMinutes),
            SigningCredentials = _signingCredentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}