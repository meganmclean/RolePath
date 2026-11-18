using System.Security.Claims;

namespace RolePath.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue("sub")
               ?? throw new UnauthorizedAccessException("Authenticated user ID is missing.");
    }
}