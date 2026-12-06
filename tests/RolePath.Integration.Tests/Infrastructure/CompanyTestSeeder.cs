using RolePath.Domain.Entities;
using RolePath.Infrastructure.Persistence;
using RolePath.Tests.Shared;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.Infrastructure;

public static class CompanyTestSeeder
{
    public static async Task<Company> SeedAsync(ApplicationDbContext context, string userId, string name)
    {
        var company = TestCompany.Create(userId, name);
        
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        return company;
    }
}