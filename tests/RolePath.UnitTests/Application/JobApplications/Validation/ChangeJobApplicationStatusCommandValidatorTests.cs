using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class ChangeJobApplicationStatusCommandValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    private readonly FixedUserClock _clock = new(Today);
    private readonly ChangeJobApplicationStatusCommandValidator _validator;

    public ChangeJobApplicationStatusCommandValidatorTests()
    {
        _validator = new ChangeJobApplicationStatusCommandValidator(_clock);
    }

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var result = _validator.TestValidate(JobApplicationValidatorCommands.ValidChangeStatus());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Status_WhenNotDefined_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidChangeStatus() with { Status = (ApplicationStatus)99 };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(jobApplication => jobApplication.Status);
    }

    [Fact]
    public void Version_WhenEmpty_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidChangeStatus() with { Version = Guid.Empty };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(jobApplication => jobApplication.Version);
    }

    [Fact]
    public void AppliedOn_WhenTomorrow_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidChangeStatus() with { AppliedOn = _clock.Today.AddDays(1) };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(jobApplication => jobApplication.AppliedOn);
    }

    [Theory]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public void Note_AtMaximumLength_PassesUpTo1000(int length, bool expectedValid)
    {
        var command = JobApplicationValidatorCommands.ValidChangeStatus() with { Note = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(jobApplication => jobApplication.Note);
    }
}