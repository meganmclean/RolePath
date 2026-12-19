using RolePath.Domain.Enums;

namespace RolePath.Application.Interviews.Commands;

public interface IInterviewDetailsCommand
{
    Guid JobApplicationId { get; }
    InterviewType InterviewType { get; }
    DateTime ScheduledStartUtc { get; }
    int? DurationMinutes { get; }
    string? Interviewer { get; }
    string? LocationOrMeetingUrl { get; }
    string? Notes { get; }
}