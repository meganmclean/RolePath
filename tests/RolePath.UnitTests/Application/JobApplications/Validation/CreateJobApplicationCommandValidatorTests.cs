using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.TestData;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class CreateJobApplicationCommandValidatorTests
{
    private readonly CreateJobApplicationCommandValidator _validator = new();

    [Fact]
    public void WhenCommandIsValid_ValidationSucceeds()
    {
        var command = JobApplicationCommands.ValidCreate();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Fact]
    public void WhenSalaryMinExceedsMax_ValidationFails()
    {
        var command = JobApplicationCommands.ValidCreate() with
        {
            SalaryMin = 120_000, SalaryMax = 100_000, SalaryCurrency = "AUD", SalaryPeriod = SalaryPeriod.Annual
        };
        
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryMax);
    }

    [Fact]
    public void WhenSalaryProvidedWithoutCurrencyOrPeriod_ValidationFails()
    {
        var command = JobApplicationCommands.ValidCreate() 
            with { SalaryMin = 100_000, SalaryMax = 120_000, SalaryCurrency = null, SalaryPeriod = null };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryCurrency);
        result.ShouldHaveValidationErrorFor(x => x.SalaryPeriod);
    }
}