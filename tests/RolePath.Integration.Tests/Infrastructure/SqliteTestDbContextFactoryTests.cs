using FluentAssertions;

namespace RolePath.Integration.Tests.Infrastructure;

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