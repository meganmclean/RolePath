using RolePath.Domain.Entities;

namespace RolePath.Tests.Shared.TestData;

public static class TestFollowUp
{
    public static FollowUp Create(Guid applicationId, DateOnly? dueOn = null, DateTime? completedOn = null)
    {
        var timestamp = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        return new FollowUp
        {
            Id = Guid.NewGuid(),
            JobApplicationId = applicationId,
            Title = "Chase recruiter",
            Description = null,
            DueOn = dueOn ?? new DateOnly(2026, 12, 10),
            CompletedAtUtc = completedOn,
            CreatedAtUtc = timestamp,
            UpdatedAtUtc = timestamp
        };
    }
}