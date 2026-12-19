using RolePath.Domain.Enums;

namespace RolePath.Application.Interviews.Responses;

public record InterviewResponse(
    Guid Id,
    Guid JobApplicationId,
    InterviewType InterviewType,
    DateTime ScheduledStartUtc,
    int? DurationMinutes,
    string? Interviewer,
    string? LocationOrMeetingUrl,
    InterviewStatus Status,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);