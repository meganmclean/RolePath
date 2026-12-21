namespace RolePath.Application.FollowUps.Commands;

public record UpdateFollowUpCommand(string Title, string? Description, DateOnly DueOn) : IFollowUpDetailsCommand;