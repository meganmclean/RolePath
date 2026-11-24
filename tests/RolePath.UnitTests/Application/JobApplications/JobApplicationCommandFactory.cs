using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Enums;

namespace RolePath.UnitTests.Application.JobApplications;

internal static class JobApplicationCommandFactory
{
    public static CreateJobApplicationCommand CreateCommand()
    {
        return new CreateJobApplicationCommand(
            CompanyId: Guid.NewGuid(),
            JobTitle: "Test Title",
            JobUrl: "https://example.com",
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
    }

    public static UpdateJobApplicationCommand UpdateCommand()
    {
        return new UpdateJobApplicationCommand(
            CompanyId: Guid.NewGuid(),
            JobTitle: "Test Title",
            JobUrl: "https://example.com",
            Location: "Perth",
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
    }
}