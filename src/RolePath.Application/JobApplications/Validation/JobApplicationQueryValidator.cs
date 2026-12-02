using FluentValidation;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Queries;

namespace RolePath.Application.JobApplications.Validation;

public class JobApplicationQueryValidator : AbstractValidator<JobApplicationQuery>
{
    public JobApplicationQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .WithMessage("Search cannot be longer than 200 characters.");

        RuleForEach(x => x.Statuses)
            .IsInEnum();

        RuleFor(x => x.Archived)
            .IsInEnum();
        
        RuleFor(x => x.SortBy)
            .IsInEnum();

        RuleFor(x => x.PageNumber)
            .InclusiveBetween(1, 50)
            .WithMessage("Page Number between 1 and 50.");

        RuleFor(x => x.PageSize)
            .Must(x => PageSizes.Allowed.Contains(x))
            .WithMessage($"Page Size must one of: {string.Join(", ", PageSizes.Allowed)}.");
    }
}