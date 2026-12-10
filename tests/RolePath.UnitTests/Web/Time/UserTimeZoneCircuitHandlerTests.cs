using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using NSubstitute;
using RolePath.Application.Common.Time;
using RolePath.Web.Time;

namespace RolePath.UnitTests.Web.Time;

public class UserTimeZoneCircuitHandlerTests
{
    [Fact]
    public async Task OnCircuitOpenedAsync_SetsZoneFromUser()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(UserTimeZones.ClaimType, "Australia/Perth")], authenticationType: "TestUser"));

        var authStateProvider = Substitute.For<AuthenticationStateProvider>();
        authStateProvider.GetAuthenticationStateAsync().Returns(new AuthenticationState(user));

        var source = new CircuitUserTimeZoneSource();
        var handler = new UserTimeZoneCircuitHandler(authStateProvider, source);

        await handler.OnCircuitOpenedAsync(circuit: null!, CancellationToken.None);

        source.TimeZoneId.Should().Be("Australia/Perth");
    }
}