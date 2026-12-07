using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Integration.Tests.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.Persistence;

public class DateTimePersistenceTests
{
    [Fact]
    public async Task DateTime_WhenReadFromDatabase_ShouldBeUtc()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        await using var context = database.DbContext;
        
        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await context.SeedAsync(user, company);
        
        var otherRequestContext = database.CreateContext();
        
        var persistedCompany = await otherRequestContext.Companies.FirstOrDefaultAsync(c => c.Id == company.Id);

        persistedCompany.Should().NotBeNull();
        persistedCompany.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }
}