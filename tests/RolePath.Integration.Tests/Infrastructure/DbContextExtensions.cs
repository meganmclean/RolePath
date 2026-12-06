using RolePath.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure;

internal static class DbContextExtensions
{
    public static async Task SeedAsync(this ApplicationDbContext context, params object[] entities)
    {
        context.AddRange(entities);
        
        await context.SaveChangesAsync();
        
        context.ChangeTracker.Clear();
    }
}