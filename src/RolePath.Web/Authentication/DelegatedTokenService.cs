using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RolePath.Web.Authentication;

public sealed class DelegatedTokenService(IConfiguration configuration, SigningCredentials signingCredentials) : IDelegatedTokenService
{
    // private readonly Jwt _jwt = options.Value;
    public string GenerateToken(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var issuer = configuration["Jwt:Issuer"] ??
                     throw new InvalidOperationException("JWT issuer is not configured.");

        var audience = configuration["Jwt:Audience"] ??
                       throw new InvalidOperationException("JWT audience is not configured.");

        var lifetimeMinutes = configuration["Jwt:LifetimeMinutes"];

        if (!int.TryParse(lifetimeMinutes, out var minutes) || minutes <= 0)
            throw new InvalidOperationException("JWT lifetime must be greater than zero.");
        
        var now = DateTime.UtcNow;

        var descriptor = new SecurityTokenDescriptor()
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ]),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(minutes),
            SigningCredentials = signingCredentials
        };
        
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}