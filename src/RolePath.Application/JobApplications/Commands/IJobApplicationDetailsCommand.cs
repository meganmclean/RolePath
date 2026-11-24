using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Commands;

public interface IJobApplicationDetailsCommand
{
    Guid CompanyId { get; }
    string JobTitle { get; }
    string? JobUrl { get; }
    string? Location { get; }
    WorkArrangement WorkArrangement { get; }
    EmploymentType EmploymentType { get; }
    DateOnly? AppliedOn { get; }
    decimal? SalaryMin { get; }
    decimal? SalaryMax { get; }
    string? SalaryCurrency { get; }
    SalaryPeriod? SalaryPeriod { get; }
    string? Notes { get; }
}