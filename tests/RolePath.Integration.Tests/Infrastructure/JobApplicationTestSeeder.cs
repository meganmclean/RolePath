using RolePath.Domain.Entities;
using RolePath.Infrastructure.Persistence;
using RolePath.Tests.Shared;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.Infrastructure;

public static class JobApplicationTestSeeder
{
    public static async Task<JobApplication> SeedAsync(ApplicationDbContext context, string userId, Guid companyId,
        string jobTitle)
    {
        var application = TestJobApplication.Create(userId, companyId, jobTitle);
        
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        return application;
    }
    
    public static async Task SeedAsync(ApplicationDbContext context, JobApplication application)
    {
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();
    }
}