using FluentValidation;
using RolePath.Application.Common.Validation;
using RolePath.Application.Companies.Commands;

namespace RolePath.Application.Companies.Validation;

public class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(x => x.Name)
            .Must(name => name?.Trim().Length is >= 2 and <= 150)
            .WithMessage("Company name must be between 2 and 150 characters.");

        RuleFor(x => x.WebsiteUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .Must(UrlValidationRules.BeAnAbsoluteHttpOrHttpsUrl)
            .WithMessage("Website URL must be a valid absolute HTTP or HTTPS URL.")
            .When(x => x.WebsiteUrl is not null);

        RuleFor(x => x.Location)
            .MaximumLength(200);

        RuleFor(x => x.Notes)
            .MaximumLength(2000);
    }
}