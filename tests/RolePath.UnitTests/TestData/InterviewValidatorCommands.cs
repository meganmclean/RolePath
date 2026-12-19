using RolePath.Application.Interviews.Commands;
using RolePath.Domain.Enums;

namespace RolePath.UnitTests.TestData;

internal static class InterviewValidatorCommands
{
    public static CreateInterviewCommand ValidCreate() =>
        new(
            InterviewType: InterviewType.Phone,
            ScheduledStartUtc: DateTime.UtcNow.AddDays(1),
            Interviewer: "Bert",
            LocationOrMeetingUrl: "+61 (0)400 000 000",
            DurationMinutes: 60,
            Notes: "This is a test note."
        );

    public static UpdateInterviewCommand ValidUpdate() =>
        new(
            InterviewType: InterviewType.Phone,
            ScheduledStartUtc: DateTime.UtcNow.AddDays(1),
            Interviewer: "Bert",
            LocationOrMeetingUrl: "+61 (0)400 000 000",
            Status: InterviewStatus.Scheduled,
            DurationMinutes: 60,
            Notes: "This is a test note."
        );
}