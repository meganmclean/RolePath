using System;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;

namespace RolePath.Component.Tests.Infrastructure;

public class ApplicationTestData
{
    public static JobApplicationResponse CreateResponse(
        string jobTitle = "Software Developer", 
        string companyName = "Lego", 
        ApplicationStatus status = ApplicationStatus.Interested,
        string location = "Perth",
        bool isArchived = false)
    {
        return new JobApplicationResponse(
            Id: Guid.NewGuid(),
            CompanyId: Guid.NewGuid(),
            CompanyName: companyName,
            JobTitle: jobTitle,
            JobUrl: null,
            Location: location,
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            Status: status,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null,
            IsArchived: isArchived,
            CreatedAtUtc: DateTime.UtcNow.AddDays(-1),
            UpdatedAtUtc: DateTime.UtcNow,
            Version: Guid.NewGuid());
    }
}