using FluentValidation;
using RolePath.Application.Common.Time;

namespace RolePath.Application.Common.Validation;

internal static class DateValidationRules
{
    public static IRuleBuilderOptions<T, DateOnly?> NotInTheFuture<T>(
        this IRuleBuilder<T, DateOnly?> rule, IUserClock clock) =>
        rule.LessThanOrEqualTo(_ => clock.Today)
            .WithMessage("{PropertyName} cannot be in the future.");
}