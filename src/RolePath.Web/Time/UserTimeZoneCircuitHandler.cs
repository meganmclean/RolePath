using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace RolePath.Web.Time;

public sealed class UserTimeZoneCircuitHandler : CircuitHandler
{
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly CircuitUserTimeZoneSource _source;


    public UserTimeZoneCircuitHandler(AuthenticationStateProvider authStateProvider, CircuitUserTimeZoneSource source)
    {
        _authStateProvider = authStateProvider;
        _source = source;
    }

    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var authState = await _authStateProvider.GetAuthenticationStateAsync();
        _source.SetFrom(authState.User);
    }
}