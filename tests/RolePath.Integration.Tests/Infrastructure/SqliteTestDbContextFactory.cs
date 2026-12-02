using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RolePath.Infrastructure.Persistence;
using RolePath.Integration.Tests.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure;

public class SqliteTestDbContextFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public ApplicationDbContext DbContext { get; }

    private SqliteTestDbContextFactory(SqliteConnection connection, ApplicationDbContext dbContext)
    {
        _connection = connection;
        DbContext = dbContext;
    }

    public static async Task<SqliteTestDbContextFactory> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);

        try
        {
            await context.Database.EnsureCreatedAsync();

            return new SqliteTestDbContextFactory(connection, context);
        }
        catch
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Creates an additional context on the same in-memory database,
    /// e.g. to simulate a second request. The caller disposes it.
    /// </summary>
    public ApplicationDbContext CreateContext(params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(interceptors)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>
    /// Creates a service on its own context whose first save is preceded by
    /// <paramref name="competingChange"/>, run as another request.
    /// </summary>
    public RaceScenario<TService> CreateRace<TService>(Func<ApplicationDbContext, TService> createService,
        Func<CancellationToken, Task> competingChange)
    {
        var interceptor = new BeforeSaveInterceptor(competingChange);
        var serviceContext = CreateContext(interceptor);

        return new RaceScenario<TService>(serviceContext, interceptor, createService(serviceContext));
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }
}