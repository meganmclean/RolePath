namespace RolePath.Application.FollowUps.Responses;

public record FollowUpResponse(
    Guid Id,
    Guid JobApplicationId,
    string Title,
    string? Description,
    DateOnly DueOn,
    DateTime? CompletedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);