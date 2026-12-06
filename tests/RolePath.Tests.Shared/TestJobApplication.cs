using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared;

public static class TestJobApplication
{
    public static JobApplication Create(
        string userId,
        Guid companyId,
        string jobTitle = "Software Engineer",
        ApplicationStatus status = ApplicationStatus.Interested,
        DateOnly? appliedOn = null,
        bool isArchived = false)
    {
        if(RequiresAppliedOn(status) && appliedOn is null)
            throw new ArgumentException($"{status} requires appliedOn", nameof(appliedOn));
        
        
        var now = DateTime.UtcNow;
        return new JobApplication
        {
            UserId = userId,
            CompanyId = companyId,
            JobTitle = jobTitle,
            JobUrl = null,
            Location = null,
            WorkArrangement = WorkArrangement.Unspecified,
            EmploymentType = EmploymentType.Unspecified,
            ApplicationStatus = status,
            AppliedOn = appliedOn,
            SalaryMin = null,
            SalaryMax = null,
            SalaryCurrency = null,
            SalaryPeriod = null,
            Notes = null,
            IsArchived = isArchived,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid(),
        };
    }
    
    public static bool RequiresAppliedOn(ApplicationStatus status)
        => status is ApplicationStatus.Applied or
                     ApplicationStatus.Interviewing or
                     ApplicationStatus.Offered or
                     ApplicationStatus.Accepted or
                     ApplicationStatus.Rejected;
}