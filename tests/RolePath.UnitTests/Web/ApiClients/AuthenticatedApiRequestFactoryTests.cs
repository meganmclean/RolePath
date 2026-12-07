using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.UnitTests.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Authentication;

namespace RolePath.UnitTests.Web.ApiClients;

public class AuthenticatedApiRequestFactoryTests
{
    [Fact]
    public async Task CreateAsync_WhenUserIsAuthenticated_AttachesBearerToken()
    {
        const string userId = "test-user-id";
        const string token = "test-jwt-token";
        
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], authenticationType: "TestUser");

        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        
        authStateProvider.GetAuthenticationStateAsync().Returns(new AuthenticationState(new ClaimsPrincipal(identity)));

        var tokenService = Substitute.For<IDelegatedTokenService>();
        
        tokenService.GenerateToken(userId).Returns(token);
        
        var factory = new AuthenticatedApiRequestFactory(authStateProvider, tokenService);

        using var request = await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        request.Method.Should().Be(HttpMethod.Get);
        request.RequestUri!.ToString().Should().Be(TestRoutes.Companies);
        request.Headers.Authorization!.Scheme.Should().Be("Bearer");
        request.Headers.Authorization.Parameter.Should().Be(token);

        tokenService.Received(1).GenerateToken(userId);
    }

    [Fact]
    public async Task CreateAsync_WhenUserIsUnauthenticated_ThrowsUnauthorizedAccessException()
    {
        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        authStateProvider.GetAuthenticationStateAsync()
            .Returns(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        
        var tokenService = Substitute.For<IDelegatedTokenService>();

        var factory = new AuthenticatedApiRequestFactory(authStateProvider, tokenService);
        
        Func<Task> act = async () => await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);
        
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        
        tokenService.DidNotReceiveWithAnyArgs().GenerateToken(default!);
    }

    [Fact]
    public async Task CreateAsync_WhenUserIdIsMissing_ThrowsUnauthorizedAccessException()
    {
        var identity = new ClaimsIdentity(authenticationType: "Test");
        
        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        authStateProvider.GetAuthenticationStateAsync().Returns(new AuthenticationState(new ClaimsPrincipal(identity)));
        
        var tokenService = Substitute.For<IDelegatedTokenService>();
        
        var factory = new AuthenticatedApiRequestFactory(authStateProvider, tokenService);
        
        Func<Task> act = async () => await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);
        
        await act.Should().ThrowAsync<UnauthorizedAccessException>();

        tokenService.DidNotReceiveWithAnyArgs().GenerateToken(default!);
    }
}