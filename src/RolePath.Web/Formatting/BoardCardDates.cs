using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.Web.Formatting;

public readonly record struct RelevantDate(string Label, DateOnly Date);

public static class BoardCardDates
{
    public static RelevantDate GetRelevantDate(this IUserClock clock, BoardCardResponse card)
    {
        if (card.Status == ApplicationStatus.Interested)
            return new RelevantDate("Created", clock.ToUserDate(card.CreatedAtUtc));

        if (JobApplicationDateRules.RequiresAppliedOn(card.Status) && card.AppliedOn is { } appliedOn)
            return new RelevantDate("Applied", appliedOn);

        return new RelevantDate("Updated", clock.ToUserDate(card.UpdatedAtUtc));
    }
}