using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using RolePath.Application.Common.Time;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Authentication;

namespace RolePath.UnitTests.Web.ApiClients;

public class AuthenticatedApiRequestFactoryTests
{
    private const string UserId = "test-user-id";

    private readonly AuthenticationStateProvider _authStateProvider = Substitute.For<AuthenticationStateProvider>();
    private readonly IDelegatedTokenService _tokenService = Substitute.For<IDelegatedTokenService>();

    [Fact]
    public async Task CreateAsync_WhenUserIsAuthenticated_AttachesBearerToken()
    {
        const string token = "test-jwt-token";
        _tokenService.GenerateToken(UserId, Arg.Any<string?>()).Returns(token);

        var factory = CreateFactoryFor(new Claim(ClaimTypes.NameIdentifier, UserId));

        using var request = await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        request.Method.Should().Be(HttpMethod.Get);
        request.RequestUri!.ToString().Should().Be(TestRoutes.Companies);
        request.Headers.Authorization!.Scheme.Should().Be("Bearer");
        request.Headers.Authorization.Parameter.Should().Be(token);

        _tokenService.Received(1).GenerateToken(UserId, Arg.Any<string?>());
    }

    [Fact]
    public async Task CreateAsync_WhenUserIsUnauthenticated_ThrowsUnauthorizedAccessException()
    {
        var factory = CreateFactory(new ClaimsIdentity());

        var act = () => factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _tokenService.DidNotReceiveWithAnyArgs().GenerateToken(default!, default);
    }

    [Fact]
    public async Task CreateAsync_WhenUserIdIsMissing_ThrowsUnauthorizedAccessException()
    {
        var factory = CreateFactoryFor();

        var act = () => factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _tokenService.DidNotReceiveWithAnyArgs().GenerateToken(default!, default);
    }

    [Fact]
    public async Task CreateAsync_WhenUserHasTimeZone_PassesItToTokenService()
    {
        var factory = CreateFactoryFor(
            new Claim(ClaimTypes.NameIdentifier, UserId),
            new Claim(UserTimeZones.ClaimType, "Australia/Perth"));

        using var request = await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        _tokenService.Received(1).GenerateToken(UserId, "Australia/Perth");
    }

    [Fact]
    public async Task CreateAsync_WhenUserHasNoTimeZone_PassesNull()
    {
        var factory = CreateFactoryFor(new Claim(ClaimTypes.NameIdentifier, UserId));

        using var request = await factory.CreateAsync(HttpMethod.Get, TestRoutes.Companies);

        _tokenService.Received(1).GenerateToken(UserId, null);
    }

    private AuthenticatedApiRequestFactory CreateFactoryFor(params Claim[] claims) =>
        CreateFactory(new ClaimsIdentity(claims, authenticationType: "TestUser"));

    private AuthenticatedApiRequestFactory CreateFactory(ClaimsIdentity identity)
    {
#pragma warning disable BL0013 // Arranging a substitute, not reading auth state
        _authStateProvider.GetAuthenticationStateAsync()
            .Returns(new AuthenticationState(new ClaimsPrincipal(identity)));
#pragma warning restore BL0013

        return new AuthenticatedApiRequestFactory(_authStateProvider, _tokenService);
    }
}