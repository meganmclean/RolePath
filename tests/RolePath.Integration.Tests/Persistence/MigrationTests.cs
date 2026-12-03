using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RolePath.Infrastructure.Persistence;
using RolePath.Integration.Tests.Infrastructure;

namespace RolePath.Integration.Tests.Persistence;

public class MigrationTests
{
    private static async Task<(SqliteConnection Connection, ApplicationDbContext Context)> CreateMigratedDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = TestDbContextOptions.Create(connection);

        var context = new ApplicationDbContext(options);

        await context.Database.MigrateAsync();
        
        return (connection, context);
    }

    [Fact]
    public async Task Migrations_ShouldCreateEveryTableInTheModel()
    {
        var (connection, context) = await CreateMigratedDatabaseAsync();
        await using var _ = connection;
        await using var __ = context;
        
        var expectedTables = context.Model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .OfType<string>()
            .Distinct()
            .ToList();

        var actualTables =
            await context.Database.SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
                .ToListAsync();

        actualTables.Should().Contain(expectedTables,
            "running the migrations from an empty database must produce every table the model maps.");
    }

    [Fact]
    public async Task Migrations_ShouldHaveNoPendingModelChanges()
    {
        var (connection, context) = await CreateMigratedDatabaseAsync();
        await using var _ = connection;
        await using var __ = context;
        
        context.Database.HasPendingModelChanges().Should().BeFalse("every model change needs a migration: run 'dotnet ef migrations add <Name>'");
    }
}