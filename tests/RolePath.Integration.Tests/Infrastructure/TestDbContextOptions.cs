using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using RolePath.Infrastructure;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure;

internal static class TestDbContextOptions
{
    private static readonly IServiceProvider ApplicationServices = new ServiceCollection()
        .AddIdentityStoreOptions()
        .BuildServiceProvider();

    public static DbContextOptions<ApplicationDbContext> Create(SqliteConnection connection,
        params IInterceptor[] interceptors) =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .UseApplicationServiceProvider(ApplicationServices)
            .AddInterceptors(interceptors)
            .Options;
}