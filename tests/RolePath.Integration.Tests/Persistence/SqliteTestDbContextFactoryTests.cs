using FluentAssertions;
using RolePath.Integration.Tests.Infrastructure;

namespace RolePath.Integration.Tests.Persistence;

public class SqliteTestDbContextFactoryTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateDatabase()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var canConnect = await database.DbContext.Database.CanConnectAsync();
        
        canConnect.Should().BeTrue();
    }
}