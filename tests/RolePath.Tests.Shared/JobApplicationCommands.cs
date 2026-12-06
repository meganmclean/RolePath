using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared;

public class JobApplicationCommands
{
    public static CreateJobApplicationCommand ValidCreate(Guid companyId)
    {
        return new CreateJobApplicationCommand(
            CompanyId: companyId,
            JobTitle: "Software Engineer",
            JobUrl: "https://lego.com.au",
            Location: "Perth",
            WorkArrangement: WorkArrangement.Remote,
            EmploymentType: EmploymentType.FullTime,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null);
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
}