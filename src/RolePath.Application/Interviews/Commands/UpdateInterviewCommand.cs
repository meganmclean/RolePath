using RolePath.Domain.Enums;

namespace RolePath.Application.Interviews.Commands;

public record UpdateInterviewCommand(
    Guid JobApplicationId,
    InterviewType InterviewType,
    DateTime ScheduledStartUtc,
    int? DurationMinutes,
    string? Interviewer,
    string? LocationOrMeetingUrl,
    InterviewStatus InterviewStatus,
    string? Notes) : IInterviewDetailsCommand;