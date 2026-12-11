using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.Application.JobApplications.Responses;

public record JobApplicationResponse(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string JobTitle,
    string? JobUrl,
    string? Location,
    WorkArrangement WorkArrangement,
    EmploymentType EmploymentType,
    ApplicationStatus Status,
    DateOnly? AppliedOn,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string? SalaryCurrency,
    SalaryPeriod? SalaryPeriod,
    string? Notes,
    bool IsArchived,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid Version)
{
    public IReadOnlyList<ApplicationStatus> AllowedNextStatuses => ApplicationStatusTransitions.AllowedNext(Status);
}