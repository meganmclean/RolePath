using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using RolePath.Web.Authentication;

namespace RolePath.Web;

public class RolePathApiClient(HttpClient httpClient, IDelegatedTokenService tokenService)
{
    public async Task<string?> GetCurrentUserIdAsync(AuthenticationStateProvider authStateProvider,
        CancellationToken cancellationToken = default)
    {
        // Get user from the Blazor circuit
        var authState = await authStateProvider.GetAuthenticationStateAsync();
        
        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("The user is not authenticated.");

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if(string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("The authenticated user has no identifier.");

        var token = tokenService.GenerateToken(userId);

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/auth/me");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        
        // Send to the api
        using var response = await httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();
        
        var result = await response.Content.ReadFromJsonAsync<UserResponse>(cancellationToken);
        
        return result?.UserId;
    }

    private record UserResponse(string UserId);
}