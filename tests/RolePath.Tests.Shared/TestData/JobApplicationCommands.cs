using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared.TestData;

public static class JobApplicationCommands
{
    public static CreateJobApplicationCommand ValidCreate(Guid companyId)
    {
        return new CreateJobApplicationCommand(
            CompanyId: companyId,
            JobTitle: "Software Engineer",
            JobUrl: "https://lego.com.au",
            Location: "Perth",
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null);
    }

    /// <summary>
    /// For validator tests only.
    /// </summary>
    public static CreateJobApplicationCommand ValidCreate()
    {
        return new CreateJobApplicationCommand(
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
    }

    /// <summary>
    /// For validator tests only.
    /// </summary>
    public static UpdateJobApplicationCommand ValidUpdate()
    {
        return new UpdateJobApplicationCommand(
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
    }

    public static UpdateJobApplicationCommand UpdateFor(JobApplication application)
    {
        return new UpdateJobApplicationCommand(
            CompanyId: application.CompanyId,
            JobTitle: application.JobTitle,
            JobUrl: application.JobUrl,
            Location: application.Location,
            WorkArrangement: application.WorkArrangement,
            EmploymentType: application.EmploymentType,
            AppliedOn: application.AppliedOn,
            SalaryMin: application.SalaryMin,
            SalaryMax: application.SalaryMax,
            SalaryCurrency: application.SalaryCurrency,
            SalaryPeriod: application.SalaryPeriod,
            Notes: application.Notes,
            Version: application.Version);
    }

    /// <summary>For validator tests only.</summary>
    public static ChangeJobApplicationStatusCommand ValidChangeStatus() =>
        new(Status: ApplicationStatus.Applied, Version: Guid.NewGuid(), AppliedOn: null, Note: null);

    public static ChangeJobApplicationStatusCommand ChangeStatusFor(JobApplication application,
        ApplicationStatus status, DateOnly? appliedOn = null) =>
        new(status, application.Version, AppliedOn: appliedOn, Note: null);
}