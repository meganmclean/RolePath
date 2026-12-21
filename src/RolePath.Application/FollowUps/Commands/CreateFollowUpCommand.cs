namespace RolePath.Application.FollowUps.Commands;

public record CreateFollowUpCommand(string Title, string? Description, DateOnly DueOn) : IFollowUpDetailsCommand;