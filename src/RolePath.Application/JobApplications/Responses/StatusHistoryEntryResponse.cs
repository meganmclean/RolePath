using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Responses;

public record StatusHistoryEntryResponse(
    Guid Id,
    ApplicationStatus? FromStatus,
    ApplicationStatus ToStatus,
    DateTime ChangedAtUtc,
    string? Note);