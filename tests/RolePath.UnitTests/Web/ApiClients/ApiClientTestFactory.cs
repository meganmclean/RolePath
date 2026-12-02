using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using RolePath.Web.ApiClients;
using RolePath.Web.Authentication;

namespace RolePath.UnitTests.Web.ApiClients;

/// <summary>
/// Building blocks for typed API client tests. An HttpClient backed by a fake
/// handler, and a request factory for a signed in test user.
/// </summary>
public static class ApiClientTestFactory
{
    public const string TestUserId = "test-user-id";
    public const string TestToken = "test-jwt-token";

    private static readonly Uri BaseAddress = new("https://localhost:5001");

    /// <summary>
    /// The caller owns and disposes the returned client.
    /// </summary>
    public static HttpClient CreateHttpClient(HttpMessageHandler handler) 
        => new(handler) { BaseAddress = BaseAddress };

    public static AuthenticatedApiRequestFactory CreateRequestFactory(string userId = TestUserId)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], authenticationType: "Test"));

        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        authStateProvider.GetAuthenticationStateAsync()
            .Returns(Task.FromResult(new AuthenticationState(principal)));

        var tokenService = Substitute.For<IDelegatedTokenService>();
        tokenService.GenerateToken(userId).Returns(TestToken);

        return new AuthenticatedApiRequestFactory(authStateProvider, tokenService);
    }
}