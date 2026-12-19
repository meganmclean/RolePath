using FluentValidation;
using RolePath.Application.Interviews.Commands;

namespace RolePath.Application.Interviews.Validation;

public abstract class InterviewDetailsCommandValidator<T> : AbstractValidator<T> where T : IInterviewDetailsCommand
{
    protected InterviewDetailsCommandValidator()
    {
        RuleFor(interview => interview.JobApplicationId)
            .NotEmpty()
            .WithMessage("Job application is required.");

        RuleFor(interview => interview.InterviewType)
            .IsInEnum();

        RuleFor(interview => interview.ScheduledStartUtc)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Scheduled start is required.")
            .Must(start => start.Kind == DateTimeKind.Utc)
            .WithMessage("Scheduled start must be a UTC time (ending in Z)");

        RuleFor(interview => interview.DurationMinutes)
            .InclusiveBetween(1, 480)
            .WithMessage("Duration must be between 1 and 480 minutes.");

        RuleFor(interview => interview.Interviewer)
            .MaximumLength(200)
            .WithMessage("Interviewer can be no more than 200 characters.");

        RuleFor(interview => interview.LocationOrMeetingUrl)
            .MaximumLength(2048)
            .WithMessage("Location or Meeting URL can be no longer than 2048 characters");

        RuleFor(interview => interview.Notes)
            .MaximumLength(5000)
            .WithMessage("Notes can be no longer than 5000 characters.");

    }
}