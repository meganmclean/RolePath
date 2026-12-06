using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RolePath.Api.Tests.Infrastructure;

namespace RolePath.Api.Tests.Endpoints;

public sealed class AuthenticationEndpointTests
{
    [Fact]
    public async Task GetMe_WithValidToken_ReturnsUserId()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();

        const string userId = "test-user-123";

        var token = GenerateTestToken(factory.CreateSigningCredentials());

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadJsonAsync<UserResponse>();

        result.Should().NotBeNull();
        result.UserId.Should().Be(userId);
    }

    [Fact]
    public async Task GetMe_WithInvalidSignature_ReturnUnauthorised()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();

        using var differentRsa = RSA.Create();

        var signingCredentials = new SigningCredentials(new RsaSecurityKey(differentRsa), SecurityAlgorithms.RsaSha256);
        
        var token = GenerateTestToken(signingCredentials);
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        var response = await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithMalformedToken_ReturnsUnauthorised()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "wrong-token-format");
        
        var response = await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithExpiredToken_ReturnsUnauthorised()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();

        var token = GenerateTestToken(factory.CreateSigningCredentials(), expires: DateTime.UtcNow.AddMinutes(-2));
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        var response = await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithInvalidIssuer_ReturnsUnauthorised()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();
        
        var token = GenerateTestToken(factory.CreateSigningCredentials(), issuer: "invalid-issuer");
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        var response =  await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithInvalidAudience_ReturnsUnauthorised()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();
        
        var token = GenerateTestToken(factory.CreateSigningCredentials(), audience: "invalid-audience");
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        var response = await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetMe_WhenSubjectIsMissingOrEmpty_ReturnsUnauthorised(string? userId)
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        using var client = factory.CreateClient();

        var token = GenerateTestToken(factory.CreateSigningCredentials(), userId: userId);
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        var response = await client.GetAsync("/api/v1/auth/me");
        
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
    
    private sealed record UserResponse(string UserId);

    private static string GenerateTestToken(SigningCredentials signingCredentials, string? userId = "test-user-123",
        string issuer = "RolePath.Web", string audience = "RolePath.Api", DateTime? expires = null)
    {
        var now = DateTime.UtcNow;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(
                userId is null 
                    ? []
                    : [new Claim("sub", userId)]),
            IssuedAt = now,
            NotBefore = now.AddMinutes(-10),
            Expires = expires ?? now.AddMinutes(5),

            SigningCredentials = signingCredentials
        };
        
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}