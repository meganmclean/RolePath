using RolePath.Application.FollowUps.Commands;

namespace RolePath.UnitTests.TestData;

internal static class FollowUpValidatorCommands
{
    public static CreateFollowUpCommand ValidCreate()
    {
        var dueOn = new DateOnly(2026, 12, 20);

        return new CreateFollowUpCommand(
            Title: "Test Title",
            Description: "Test Description",
            DueOn: dueOn
        );
    }
}