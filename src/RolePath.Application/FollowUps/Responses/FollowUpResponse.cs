namespace RolePath.Application.FollowUps.Responses;

public record FollowUpResponse(
    Guid Id,
    Guid ApplicationId,
    string Title,
    string? Description,
    DateOnly DueOn,
    DateTime? CompletedAtUtc,
    DateOnly CreatedAtUtc,
    DateTime UpdatedAtUtc);