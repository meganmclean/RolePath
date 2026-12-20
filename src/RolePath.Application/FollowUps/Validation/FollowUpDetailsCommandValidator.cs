using FluentValidation;
using RolePath.Application.FollowUps.Commands;

namespace RolePath.Application.FollowUps.Validation;

public abstract class FollowUpDetailsCommandValidator<T> : AbstractValidator<T> where T : IFollowUpDetailsCommand
{
    protected FollowUpDetailsCommandValidator()
    {
        RuleFor(followUp => followUp.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Title is required.")
            .Must(title => title?.Trim().Length is >= 2 and <= 150)
            .WithMessage("Title must be between 2 and 150 characters in length.");

        RuleFor(followUp => followUp.Description)
            .MaximumLength(2000)
            .WithMessage("Description can be no more than 2000 characters in length.");

        RuleFor(followUp => followUp.DueOn)
            .NotEmpty()
            .WithMessage("Due date is required.");
    }
}