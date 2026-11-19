using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RolePath.Infrastructure.Persistence;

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
    
    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }
}