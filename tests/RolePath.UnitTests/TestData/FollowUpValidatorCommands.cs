using RolePath.Application.FollowUps.Commands;

namespace RolePath.UnitTests.TestData;

internal static class FollowUpValidatorCommands
{
    public static CreateFollowUpCommand ValidCreate()
    {
        var dueOn = DateOnly.FromDateTime(new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc));

        return new CreateFollowUpCommand(
            Title: "Test Title",
            Description: "Test Description",
            DueOn: dueOn
        );
    }
}