using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RolePath.UnitTests.Web.Authentication;

public class DelegatedTokenServiceTests
{
    
    [Fact]
    public async Task GenerateToken_CreatesValidSignedToken()
    {
        using var privateRsa = RSA.Create(2048);
        using var publicRsa = RSA.Create();

        publicRsa.ImportParameters(privateRsa.ExportParameters(false));

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "RolePath.Web",
                    ["Jwt:Audience"] = "RolePath.Api",
                    ["Jwt:LifetimeMinutes"] = "5"
                })
            .Build();

        var credentials = new SigningCredentials(new RsaSecurityKey(privateRsa), SecurityAlgorithms.RsaSha256);
        
        var service = new DelegatedTokenService(configuration, credentials);

        var token = service.GenerateToken("test-user-123");
        
        var validationResult = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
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
        
        validationResult.IsValid.Should().BeTrue();

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.Subject.Should().Be("test-user-123");
        jwt.Alg.Should().Be(SecurityAlgorithms.RsaSha256);
    }

    [Fact]
    public void GenerateToken_ReturnsJwt()
    {
        using var rsa = RSA.Create(2048);
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "RolePath.Web",
                    ["Jwt:Audience"] = "RolePath.Api",
                    ["Jwt:LifetimeMinutes"] = "5"
                })
            .Build();

        var credentials = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);
        var service = new DelegatedTokenService(configuration, credentials);
        
        var token = service.GenerateToken("test-user-123");

        token.Should().NotBeNullOrWhiteSpace();
    }
}