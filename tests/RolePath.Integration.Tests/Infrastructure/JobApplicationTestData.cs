using RolePath.Domain.Entities;

namespace RolePath.Integration.Tests.Infrastructure;

public static class JobApplicationTestData
{
    public static JobApplication Create(string userId, Guid companyId, string jobTitle = "Software Engineer")
    {
        var now = DateTime.UtcNow;

        return new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CompanyId = companyId,
            JobTitle = jobTitle,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };
    }
    
}