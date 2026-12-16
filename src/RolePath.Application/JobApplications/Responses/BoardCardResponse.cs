using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.Application.JobApplications.Responses;

public record BoardCardResponse(
    Guid Id,
    string CompanyName,
    string JobTitle,
    ApplicationStatus Status,
    DateTime CreatedAtUtc,
    DateOnly? AppliedOn,
    DateTime UpdatedAtUtc,
    Guid Version)
{
    public IReadOnlyList<ApplicationStatus> AllowedNextStatuses => ApplicationStatusTransitions.AllowedNext(Status);
}