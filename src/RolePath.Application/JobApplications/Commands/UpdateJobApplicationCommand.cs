using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Commands;

public record UpdateJobApplicationCommand(
    Guid CompanyId, 
    string JobTitle, 
    string? JobUrl, 
    string? Location, 
    WorkArrangement WorkArrangement, 
    EmploymentType EmploymentType, 
    DateOnly? AppliedOn, 
    decimal? SalaryMin, 
    decimal? SalaryMax, 
    string? SalaryCurrency, 
    SalaryPeriod? SalaryPeriod, 
    string? Notes,
    Guid Version) : IJobApplicationDetailsCommand;