using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure;

public static class UserTestSeeder
{
    public static async Task<ApplicationUser> SeedAsync(ApplicationDbContext context,
        string email)
    {
        var user = UserTestData.Create(email);
        
        context.Users.Add(user);
        await context.SaveChangesAsync();
        
        return user;
    }
}