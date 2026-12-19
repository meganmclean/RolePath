using FluentValidation;
using RolePath.Application.Interviews.Commands;

namespace RolePath.Application.Interviews.Validation;

public sealed class UpdateInterviewCommandValidator : InterviewDetailsCommandValidator<UpdateInterviewCommand>
{
    public UpdateInterviewCommandValidator()
    {
        RuleFor(interview => interview.Status)
            .IsInEnum();
    }
}