using Microsoft.Extensions.DependencyInjection;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Api.Tests.Infrastructure;

internal static class DatabaseSeeder
{
    public static async Task SeedAsync(RolePathApiFactory factory, Action<ApplicationDbContext> seed)
    {
        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        seed(context);

        await context.SaveChangesAsync();
    }
}