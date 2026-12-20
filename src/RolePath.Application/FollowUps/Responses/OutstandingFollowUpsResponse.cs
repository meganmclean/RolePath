namespace RolePath.Application.FollowUps.Responses;

public record OutstandingFollowUpsResponse(
    IReadOnlyList<OutstandingFollowUpResponse> Overdue,
    IReadOnlyList<OutstandingFollowUpResponse> DueToday,
    IReadOnlyList<OutstandingFollowUpResponse> Upcoming);