using FluentValidation;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public sealed class CreateJobApplicationCommandValidator : JobApplicationDetailsCommandValidator<CreateJobApplicationCommand>
{
    public CreateJobApplicationCommandValidator()
    {
    }
}