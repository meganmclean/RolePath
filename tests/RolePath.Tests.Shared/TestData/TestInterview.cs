using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared.TestData;

public static class TestInterview
{
    public static Interview Create(Guid applicationId)
    {
        var timestamp = DateTime.UtcNow.AddDays(-1);
        var scheduledStart = DateTime.Today.AddDays(1);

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