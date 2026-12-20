namespace RolePath.Application.FollowUps.Responses;

public record OutstandingFollowUpResponse(
    Guid Id,
    Guid JobApplicationId,
    string Title,
    DateOnly DueOn,
    string JobTitle,
    string CompanyName);