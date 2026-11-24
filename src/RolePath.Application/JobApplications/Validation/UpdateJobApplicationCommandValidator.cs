using FluentValidation;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public class UpdateJobApplicationCommandValidator : AbstractValidator<UpdateJobApplicationCommand>
{
    public UpdateJobApplicationCommandValidator()
    {
        RuleFor(x => x.Version)
            .NotEmpty()
            .WithMessage("Version is required.");
    }
}