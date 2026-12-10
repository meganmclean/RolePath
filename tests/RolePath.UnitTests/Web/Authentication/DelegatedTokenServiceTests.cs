using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RolePath.Application.Common.Time;
using RolePath.UnitTests.Infrastructure;
using RolePath.Web.Authentication;

namespace RolePath.UnitTests.Web.Authentication;

public class DelegatedTokenServiceTests
{
    [Fact]
    public async Task GenerateToken_CreatesValidSignedToken()
    {
        using var privateRsa = RSA.Create(2048);
        using var publicRsa = RSA.Create();

        publicRsa.ImportParameters(privateRsa.ExportParameters(false));

        var service = CreateService(privateRsa);

        var token = service.GenerateToken("test-user-123", timeZoneId: null);

        var validationResult = await ValidateTokenAsync(token, publicRsa);

        validationResult.IsValid.Should().BeTrue();

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.Subject.Should().Be("test-user-123");
        jwt.Alg.Should().Be(SecurityAlgorithms.RsaSha256);
    }

    [Fact]
    public async Task GenerateToken_WithTimeZone_IncludesZoneinfoClaim()
    {
        using var privateRsa = RSA.Create(2048);
        using var publicRsa = RSA.Create();

        publicRsa.ImportParameters(privateRsa.ExportParameters(false));

        var service = CreateService(privateRsa);

        var token = service.GenerateToken("test-user-123", timeZoneId: "Australia/Perth");

        var validationResult = await ValidateTokenAsync(token, publicRsa);

        validationResult.IsValid.Should().BeTrue();

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.Subject.Should().Be("test-user-123");
        jwt.Alg.Should().Be(SecurityAlgorithms.RsaSha256);
        jwt.TryGetClaim(UserTimeZones.ClaimType, out var claim).Should().BeTrue();
        claim.Value.Should().Be("Australia/Perth");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GenerateToken_WithoutTimeZone_OmitsZoneinfoClaim(string? timeZoneId)
    {
        using var privateRsa = RSA.Create(2048);
        using var publicRsa = RSA.Create();

        publicRsa.ImportParameters(privateRsa.ExportParameters(false));

        var service = CreateService(privateRsa);

        var token = service.GenerateToken("test-user-123", timeZoneId: timeZoneId);

        var validationResult = await ValidateTokenAsync(token, publicRsa);

        validationResult.IsValid.Should().BeTrue();

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.Subject.Should().Be("test-user-123");
        jwt.Alg.Should().Be(SecurityAlgorithms.RsaSha256);
        var found = jwt.TryGetClaim(UserTimeZones.ClaimType, out var claim);
        found.Should().BeFalse();
        claim.Should().BeNull();
    }

    private static DelegatedTokenService CreateService(RSA rsa) =>
        new(Options.Create(WebJwtOptionsFactory.Create()),
            new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256));

    private static async Task<TokenValidationResult> ValidateTokenAsync(string token, RSA publicRsa)
    {
        return await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "RolePath.Web",

            ValidateAudience = true,
            ValidAudience = "RolePath.Api",

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new RsaSecurityKey(publicRsa),

            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],

            ClockSkew = TimeSpan.Zero
        });
    }
}