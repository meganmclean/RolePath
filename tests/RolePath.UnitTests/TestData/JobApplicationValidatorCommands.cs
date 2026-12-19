using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Enums;

namespace RolePath.UnitTests.TestData;

internal static class JobApplicationValidatorCommands
{
    public static CreateJobApplicationCommand ValidCreate() =>
        new(
            CompanyId: Guid.NewGuid(),
            JobTitle: "Software Engineer",
            JobUrl: "https://seek.com.au",
            Location: "Perth",
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null
        );

    public static UpdateJobApplicationCommand ValidUpdate() =>
        new(
            CompanyId: Guid.NewGuid(),
            JobTitle: "DevOps Engineer",
            JobUrl: "https://linkedin.com",
            Location: "Sydney",
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null,
            Version: Guid.NewGuid()
        );

    public static ChangeJobApplicationStatusCommand ValidChangeStatus() => new(Status: ApplicationStatus.Applied,
        Version: Guid.NewGuid(), AppliedOn: null, Note: null);
}