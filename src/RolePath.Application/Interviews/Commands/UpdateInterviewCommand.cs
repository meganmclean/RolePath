using RolePath.Domain.Enums;

namespace RolePath.Application.Interviews.Commands;

public record UpdateInterviewCommand(
    InterviewType InterviewType,
    DateTime ScheduledStartUtc,
    int? DurationMinutes,
    string? Interviewer,
    string? LocationOrMeetingUrl,
    InterviewStatus Status,
    string? Notes) : IInterviewDetailsCommand;