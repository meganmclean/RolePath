using FluentValidation;
using RolePath.Application.Common.Time;
using RolePath.Application.Common.Validation;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public class ChangeJobApplicationStatusCommandValidator : AbstractValidator<ChangeJobApplicationStatusCommand>
{
    public ChangeJobApplicationStatusCommandValidator(IUserClock clock)
    {
        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.AppliedOn)
            .NotInTheFuture(clock);

        RuleFor(x => x.Version)
            .NotEmpty();

        RuleFor(x => x.Note)
            .MaximumLength(1000);
    }
}