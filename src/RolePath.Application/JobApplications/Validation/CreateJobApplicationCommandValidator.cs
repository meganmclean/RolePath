using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public sealed class CreateJobApplicationCommandValidator : JobApplicationDetailsCommandValidator<CreateJobApplicationCommand>
{
    public CreateJobApplicationCommandValidator(IUserClock clock) : base(clock)
    {
    }
}