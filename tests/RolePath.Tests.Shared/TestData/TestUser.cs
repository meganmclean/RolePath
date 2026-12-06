using RolePath.Infrastructure.Identity;

namespace RolePath.Tests.Shared.TestData;

public static class TestUser
{
    public static ApplicationUser Create(string email = "user@example.com")
    {
        return new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}