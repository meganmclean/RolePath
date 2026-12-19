using RolePath.Application.Interviews.Commands;
using RolePath.Domain.Enums;

namespace RolePath.Tests.Shared.TestData;

public static class InterviewCommands
{
    /// <summary>
    /// For validator tests only.
    /// </summary>
    public static CreateInterviewCommand ValidCreate()
    {
        return new CreateInterviewCommand(
            JobApplicationId: Guid.NewGuid(),
            InterviewType: InterviewType.Phone,
            ScheduledStartUtc: DateTime.UtcNow.AddDays(1),
            Interviewer: "Bert",
            LocationOrMeetingUrl: "+61 (0)400 000 000",
            DurationMinutes: 60,
            Notes: "This is a test note."
        );
    }

    /// <summary>
    /// For validator tests only.
    /// </summary>
    public static UpdateInterviewCommand ValidUpdate()
    {
        return new UpdateInterviewCommand(
            JobApplicationId: Guid.NewGuid(),
            InterviewType: InterviewType.Phone,
            ScheduledStartUtc: DateTime.UtcNow.AddDays(1),
            Interviewer: "Bert",
            LocationOrMeetingUrl: "+61 (0)400 000 000",
            InterviewStatus: InterviewStatus.Scheduled,
            DurationMinutes: 60,
            Notes: "This is a test note."
        );
    }
}