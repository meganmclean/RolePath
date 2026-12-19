using FluentValidation;
using RolePath.Application.Interviews.Commands;

namespace RolePath.Application.Interviews.Validation;

public class UpdateInterviewCommandValidator : InterviewDetailsCommandValidator<UpdateInterviewCommand>
{
    public UpdateInterviewCommandValidator()
    {
        RuleFor(interview => interview.InterviewStatus)
            .IsInEnum();
    }
}