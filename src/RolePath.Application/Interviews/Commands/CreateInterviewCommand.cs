using RolePath.Domain.Enums;

namespace RolePath.Application.Interviews.Commands;

public record CreateInterviewCommand(
    Guid JobApplicationId,
    InterviewType InterviewType,
    DateTime ScheduledStartUtc,
    int? DurationMinutes,
    string? Interviewer,
    string? LocationOrMeetingUrl,
    string? Notes) : IInterviewDetailsCommand;