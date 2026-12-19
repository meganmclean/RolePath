using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.UnitTests.Infrastructure;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class CreateJobApplicationCommandValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    private readonly FixedUserClock _clock = new(Today);
    private readonly CreateJobApplicationCommandValidator _validator;

    public CreateJobApplicationCommandValidatorTests()
    {
        _validator = new CreateJobApplicationCommandValidator(_clock);
    }

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var command = JobApplicationValidatorCommands.ValidCreate();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CompanyId_WhenEmpty_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { CompanyId = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.CompanyId);
    }

    [Fact]
    public void JobTitle_WhenNull_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { JobTitle = null! };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.JobTitle);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData(" a ")]
    public void JobTitle_WhenTooShort_Fails(string jobTitle)
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { JobTitle = jobTitle };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.JobTitle);
    }

    [Fact]
    public void JobTitle_WhenTooLong_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { JobTitle = new string('A', 151) };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.JobTitle);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bert")]
    [InlineData("javascript:alert(1)")]
    [InlineData("./src")]
    [InlineData("example.com")]
    [InlineData("ftp://example")]
    public void JobUrl_WhenNotValidHttpUrl_Fails(string jobUrl)
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { JobUrl = jobUrl };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.JobUrl);
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(2048, true)]
    [InlineData(2049, false)]
    [InlineData(2085, false)]
    public void JobUrl_AtMaximumLength_PassesUpTo2048(int length, bool expectedValid)
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with
        {
            JobUrl = "https://example.com/".PadRight(length, 'a')
        };
        var result = _validator.TestValidate(command);

        ValidationAssert.AssertResult(result, nameof(CreateJobApplicationCommand.JobUrl), expectedValid);
    }

    [Fact]
    public void JobUrl_WhenNull_Passes()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { JobUrl = null };
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Location_WhenTooLong_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { Location = new string('a', 201) };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Location);
    }

    [Fact]
    public void WorkArrangement_WhenInvalid_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { WorkArrangement = (WorkArrangement)999 };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.WorkArrangement);
    }

    [Fact]
    public void EmploymentType_WhenInvalid_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { EmploymentType = (EmploymentType)999 };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.EmploymentType);
    }

    [Fact]
    public void SalaryMin_WhenNegative_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { SalaryMin = -120 };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryMin);
    }

    [Fact]
    public void SalaryMax_WhenNegative_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { SalaryMax = -120 };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryMax);
    }

    [Fact]
    public void SalaryMax_WhenLessThanSalaryMin_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with
        {
            SalaryMin = 120_000, SalaryMax = 100_000, SalaryCurrency = "AUD", SalaryPeriod = SalaryPeriod.Annual
        };

        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryMax);
    }

    [Fact]
    public void SalaryCurrencyAndPeriod_WhenSalaryProvidedWithoutCurrencyOrPeriod_Fail()
    {
        var command = JobApplicationValidatorCommands.ValidCreate()
            with
            {
                SalaryMin = 100_000, SalaryMax = 120_000, SalaryCurrency = null, SalaryPeriod = null
            };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SalaryCurrency);
        result.ShouldHaveValidationErrorFor(x => x.SalaryPeriod);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void AppliedOn_AroundToday_PassesUpToToday(int daysFromToday, bool expectedValid)
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { AppliedOn = Today.AddDays(daysFromToday) };

        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveValidationErrorFor(x => x.AppliedOn);
        else
            result.ShouldHaveValidationErrorFor(x => x.AppliedOn);
    }

    [Fact]
    public void AppliedOn_WhenClockMovesToNextDay_UsesNewDate()
    {
        var command = JobApplicationValidatorCommands.ValidCreate() with { AppliedOn = Today.AddDays(1) };

        _clock.Today = Today.AddDays(1);

        _validator.TestValidate(command).ShouldNotHaveValidationErrorFor(x => x.AppliedOn);
    }
}