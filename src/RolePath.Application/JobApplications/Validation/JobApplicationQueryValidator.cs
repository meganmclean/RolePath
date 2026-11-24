using FluentValidation;
using RolePath.Application.JobApplications.Queries;

namespace RolePath.Application.JobApplications.Validation;

public class JobApplicationQueryValidator : AbstractValidator<JobApplicationQuery>
{
    public JobApplicationQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .WithMessage("Search cannot be longer than 200 characters.");
        
        RuleFor(x => x.Status)
            .IsInEnum();
        
        RuleFor(x => x.SortBy)
            .IsInEnum();
        
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page Number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .Must(size => size is 20 or 50)
            .WithMessage("Page Size must be 20 or 50.");
    }
}