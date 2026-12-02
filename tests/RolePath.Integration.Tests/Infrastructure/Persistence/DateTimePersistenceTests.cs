using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace RolePath.Integration.Tests.Infrastructure.Persistence;

public class DateTimePersistenceTests
{
    [Fact]
    public async Task DateTime_WhenReadFromDatabase_ShouldBeUtc()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var otherRequestContext = database.CreateContext();
        
        var persistedCompany = await otherRequestContext.Companies.FirstOrDefaultAsync(c => c.Id == company.Id);

        persistedCompany.Should().NotBeNull();
        persistedCompany.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }
}