using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;
using RolePath.Tests.Shared;

namespace RolePath.Integration.Tests.Infrastructure;

public static class UserTestSeeder
{
    public static async Task<ApplicationUser> SeedAsync(ApplicationDbContext context,
        string email = "user@example.com")
    {
        var user = TestUser.Create(email);
        
        context.Users.Add(user);
        await context.SaveChangesAsync();
        
        return user;
    }
}