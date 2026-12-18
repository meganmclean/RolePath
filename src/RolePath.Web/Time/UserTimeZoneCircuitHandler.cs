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
        _authStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;

        var authState = await _authStateProvider.GetAuthenticationStateAsync();
        _source.SetFrom(authState.User);
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _authStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        return Task.CompletedTask;
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> stateTask) => _ = UpdateFromAsync(stateTask);

    private async Task UpdateFromAsync(Task<AuthenticationState> stateTask)
    {
        var authState = await stateTask;
        _source.SetFrom(authState.User);
    }
}