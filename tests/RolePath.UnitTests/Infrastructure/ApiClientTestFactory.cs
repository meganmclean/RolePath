using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Authentication;

namespace RolePath.UnitTests.Infrastructure;

/// <summary>
/// Building blocks for typed API client tests. An HttpClient backed by a fake
/// handler, and a request factory for a signed in test user.
/// </summary>
internal static class ApiClientTestFactory
{
    public const string TestUserId = "test-user-id";
    public const string TestToken = "test-jwt-token";

    private static readonly Uri BaseAddress = new("https://localhost:5001");

    /// <summary>
    /// The caller owns and disposes the returned client.
    /// </summary>
    public static HttpClient CreateHttpClient(HttpMessageHandler handler) 
        => new(handler) { BaseAddress = BaseAddress };

    // The HttpClient isn't returned for disposal: FakeHttpMessageHandler holds no resources.
    public static CompanyApiClient CreateCompanyClient(HttpMessageHandler handler)
        => new(CreateHttpClient(handler), CreateRequestFactory());

    public static JobApplicationApiClient CreateJobApplicationClient(HttpMessageHandler handler)
        => new(CreateHttpClient(handler), CreateRequestFactory());
    
    public static AuthenticatedApiRequestFactory CreateRequestFactory(string userId = TestUserId)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], authenticationType: "Test"));

        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        authStateProvider.GetAuthenticationStateAsync()
            .Returns(Task.FromResult(new AuthenticationState(principal)));

        var tokenService = Substitute.For<IDelegatedTokenService>();
        tokenService.GenerateToken(userId, Arg.Any<string?>()).Returns(TestToken);

        return new AuthenticatedApiRequestFactory(authStateProvider, tokenService);
    }
}