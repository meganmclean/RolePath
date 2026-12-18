using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using RolePath.Application.Common.Time;
using RolePath.Web.Authentication;

namespace RolePath.Web.ApiClients;

public sealed class AuthenticatedApiRequestFactory
{
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly IDelegatedTokenService _tokenService;

    public AuthenticatedApiRequestFactory(AuthenticationStateProvider authStateProvider,
        IDelegatedTokenService tokenService)
    {
        _authStateProvider = authStateProvider;
        _tokenService = tokenService;
    }

    public async Task<HttpRequestMessage> CreateAsync(HttpMethod method, string url, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

#pragma warning disable BL0013 // Read fresh on every request; nothing is cached
        var authState = await _authStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013

        ct.ThrowIfCancellationRequested();

        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("The user is not authenticated.");

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("The authenticated user has no identifier.");

        var timeZoneId = user.FindFirstValue(UserTimeZones.ClaimType);
        var token = _tokenService.GenerateToken(userId, timeZoneId);

        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return request;
    }
}