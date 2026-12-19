using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared.TestData;

public static class TestInterview
{
    public static Interview Create(Guid applicationId)
    {
        var timestamp = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
        var scheduledStart = new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);

        return new Interview
        {
            Id = Guid.NewGuid(),
            JobApplicationId = applicationId,
            InterviewType = InterviewType.Phone,
            ScheduledStartUtc = scheduledStart,
            DurationMinutes = null,
            Interviewer = null,
            LocationOrMeetingUrl = null,
            Status = InterviewStatus.Scheduled,
            Notes = null,
            CreatedAtUtc = timestamp,
            UpdatedAtUtc = timestamp
        };
    }
}