using FluentValidation;
using RolePath.Application.Companies.Queries;

namespace RolePath.Application.Companies.Validation;

public sealed class CompanyQueryValidator : AbstractValidator<CompanyQuery>
{
    public CompanyQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(150)
            .WithMessage("Search cannot be longer than 150 characters.");
    }
}