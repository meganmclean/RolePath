namespace RolePath.Application.FollowUps.Commands;

public interface IFollowUpDetailsCommand
{
    string Title { get; }
    string? Description { get; }
    DateOnly DueOn { get; }
}