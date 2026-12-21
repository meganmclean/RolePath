using RolePath.Domain.Enums;

namespace RolePath.Domain.Rules;

public static class FollowUpDueRules
{
    public const int UpcomingDays = 14;

    public static FollowUpDueGroup? Classify(DateOnly dueOn, DateOnly today)
    {
        return dueOn switch
        {
            _ when dueOn < today => FollowUpDueGroup.Overdue,
            _ when dueOn == today => FollowUpDueGroup.DueToday,
            _ when dueOn <= today.AddDays(UpcomingDays) => FollowUpDueGroup.Upcoming,
            _ => null
        };
    }
}