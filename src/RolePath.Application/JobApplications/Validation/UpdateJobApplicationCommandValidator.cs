using FluentValidation;
using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public sealed class UpdateJobApplicationCommandValidator : JobApplicationDetailsCommandValidator<UpdateJobApplicationCommand>
{
    public UpdateJobApplicationCommandValidator(IUserClock clock) : base(clock)
    {
        RuleFor(x => x.Version)
            .NotEmpty()
            .WithMessage("Version is required.");
    }
}