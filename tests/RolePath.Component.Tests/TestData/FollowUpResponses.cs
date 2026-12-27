using System;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Component.Tests.TestData;

internal static class FollowUpResponses
{
    public static FollowUpResponse Create(
        Guid? id = null,
        Guid? applicationId = null,
        string title = "Call recruiter",
        string? description = null,
        DateOnly? dueOn = null,
        DateTime? completedAtUtc = null)
    {
        var dueDate = dueOn ?? new DateOnly(2026, 12, 30);
        var created = new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc);
        var updated = new DateTime(2026, 12, 27, 8, 0, 0, DateTimeKind.Utc);

        return new FollowUpResponse(
            Id: id ?? Guid.NewGuid(),
            JobApplicationId: applicationId ?? Guid.NewGuid(),
            Title: title,
            Description: description,
            DueOn: dueDate,
            CompletedAtUtc: completedAtUtc,
            CreatedAtUtc: created,
            UpdatedAtUtc: updated
        );
    }
}