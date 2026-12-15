using System;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;

namespace RolePath.Component.Tests.TestData;

internal static class StatusHistoryEntries
{
    public static StatusHistoryEntryResponse Create(
        ApplicationStatus? fromStatus = null,
        ApplicationStatus toStatus = ApplicationStatus.Interested,
        DateTime? changedAtUtc = null,
        string? note = null) =>
        new(
            Id: Guid.NewGuid(),
            FromStatus: fromStatus,
            ToStatus: toStatus,
            ChangedAtUtc: changedAtUtc ?? DateTime.UtcNow,
            Note: note
        );
}