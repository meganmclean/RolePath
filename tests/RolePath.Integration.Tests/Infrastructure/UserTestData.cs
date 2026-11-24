using RolePath.Infrastructure.Identity;

namespace RolePath.Integration.Tests.Infrastructure;

public static class UserTestData
{
    public static ApplicationUser Create(string email) =>
        new()
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
}