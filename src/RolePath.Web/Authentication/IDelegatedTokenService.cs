namespace RolePath.Web.Authentication;

public interface IDelegatedTokenService
{
    string GenerateToken(string userId, string? timeZoneId);
}