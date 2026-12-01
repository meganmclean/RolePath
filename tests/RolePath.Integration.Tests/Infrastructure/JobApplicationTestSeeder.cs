using RolePath.Domain.Entities;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure;

public static class JobApplicationTestSeeder
{
    public static async Task<JobApplication> SeedAsync(ApplicationDbContext context, string userId, Guid companyId,
        string jobTitle)
    {
        var application = JobApplicationTestData.Create(userId, companyId, jobTitle);
        
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        return application;
    }
}