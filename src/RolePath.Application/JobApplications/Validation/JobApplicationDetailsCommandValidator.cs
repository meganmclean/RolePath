using FluentValidation;
using RolePath.Application.Common.Validation;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Validation;

public abstract class JobApplicationDetailsCommandValidator<T> : AbstractValidator<T> where T : IJobApplicationDetailsCommand
{
    protected JobApplicationDetailsCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .NotEmpty()
            .WithMessage("Company Id is required");
        
        RuleFor(x => x.JobTitle)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Job Title is required.")
            .Must(name => name?.Trim().Length is >= 2 and <= 150)
            .WithMessage("Job Title must be between 2 and 150 characters.");

        RuleFor(x => x.JobUrl)
            .MaximumLength(2048)
            .Must(UrlValidationRules.BeAnAbsoluteHttpOrHttpsUrl)
            .WithMessage("Job URL must be a valid absolute HTTP or HTTPS URL.")
            .When(x => x.JobUrl is not null);

        RuleFor(x => x.Location)
            .MaximumLength(200)
            .WithMessage("Location cannot be longer than 200 characters.");

        RuleFor(x => x.WorkArrangement)
            .IsInEnum();

        RuleFor(x => x.EmploymentType)
            .IsInEnum();
        
        RuleFor(x => x.AppliedOn)
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.Today))
            .When(x => x.AppliedOn.HasValue)
            .WithMessage("Applied On cannot be in the future.");

        RuleFor(x => x.SalaryMin)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Salary Min must be non-negative.")
            .When(x => x.SalaryMin.HasValue);

        RuleFor(x => x.SalaryMax)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Salary Max must be non-negative.")
            .When(x => x.SalaryMax.HasValue);
        
        RuleFor(x => x.SalaryMax)
            .GreaterThanOrEqualTo(x => x.SalaryMin!.Value)
            .When(x => x.SalaryMin.HasValue && x.SalaryMax.HasValue)
            .WithMessage("Salary Max must greater than or equal to Salary Min.");

        RuleFor(x => x.SalaryCurrency)
            .NotEmpty()
            .When(x => x.SalaryMin.HasValue || x.SalaryMax.HasValue)
            .WithMessage("Salary Currency must be specified when either Salary Min or Salary Max are specified.");

        RuleFor(x => x.SalaryCurrency)
            .Matches("^[A-Za-z]{3}$")
            .When(x => !string.IsNullOrEmpty(x.SalaryCurrency))
            .WithMessage("Salary Currency must be a three-letter code.");
        
        RuleFor(x => x.SalaryPeriod)
            .IsInEnum();
        
        RuleFor(x => x.SalaryPeriod)
            .NotNull()
            .When(x => x.SalaryMin.HasValue || x.SalaryMax.HasValue)
            .WithMessage("Salary Period must be specified when either Salary Min or Salary Max are specified.");

        RuleFor(x => x.Notes)
            .MaximumLength(10000)
            .WithMessage("Notes must not exceed 10000 characters.");
    }
}