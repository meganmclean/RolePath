using FluentAssertions;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.UnitTests.Domain.Rules;

public class FollowUpDueRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 20);

    [Theory]
    [InlineData(-30, FollowUpDueGroup.Overdue)]
    [InlineData(-1, FollowUpDueGroup.Overdue)]
    [InlineData(0, FollowUpDueGroup.DueToday)]
    [InlineData(1, FollowUpDueGroup.Upcoming)]
    [InlineData(FollowUpDueRules.UpcomingDays, FollowUpDueGroup.Upcoming)]
    [InlineData(FollowUpDueRules.UpcomingDays + 1, null)]
    public void Classify_ByDaysFromToday_ReturnsExpectedGroup(int daysFromToday, FollowUpDueGroup? expected)
    {
        var dueOn = Today.AddDays(daysFromToday);

        var group = FollowUpDueRules.Classify(dueOn, Today);

        group.Should().Be(expected);
    }
}