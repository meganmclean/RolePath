using FluentValidation.TestHelper;
using RolePath.Application.Interviews.Validation;
using RolePath.Domain.Enums;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.Interviews;

public class CreateInterviewCommandValidatorTests
{
    private readonly CreateInterviewCommandValidator _validator = new();

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var command = InterviewValidatorCommands.ValidCreate();
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InterviewType_WhenInvalid_Fails()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { InterviewType = (InterviewType)99 };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.InterviewType);
    }

    [Fact]
    public void ScheduledStartUtc_WhenMissing_Fails()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { ScheduledStartUtc = default };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.ScheduledStartUtc)
            .WithErrorMessage("Scheduled start is required.");
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void ScheduledStartUtc_WhenInvalidDateTimeKind_Fails(DateTimeKind kind)
    {
        var command = InterviewValidatorCommands.ValidCreate() with
        {
            ScheduledStartUtc = DateTime.SpecifyKind(new DateTime(2026, 12, 20, 1, 0, 0), kind)
        };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.ScheduledStartUtc);
    }

    [Fact]
    public void DurationMinutes_WhenNull_Passes()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { DurationMinutes = null };
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(480, true)]
    [InlineData(481, false)]
    public void DurationMinutes_AtLimits_PassesFrom1To480(int minutes, bool expectedValid)
    {
        var command = InterviewValidatorCommands.ValidCreate() with { DurationMinutes = minutes };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.DurationMinutes);
    }

    [Fact]
    public void Interviewer_WhenNull_Passes()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { Interviewer = null };
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void Interviewer_AtMaximumLength_PassesUpTo200(int length, bool expectedValid)
    {
        var command = InterviewValidatorCommands.ValidCreate() with { Interviewer = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.Interviewer);
    }

    [Fact]
    public void LocationOrMeetingUrl_WhenNull_Passes()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { LocationOrMeetingUrl = null };
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(2048, true)]
    [InlineData(2049, false)]
    public void LocationOrMeetingUrl_AtMaximumLength_PassesUpTo2048(int length, bool expectedValid)
    {
        var command = InterviewValidatorCommands.ValidCreate() with { LocationOrMeetingUrl = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.LocationOrMeetingUrl);
    }

    [Fact]
    public void Notes_WhenNull_Passes()
    {
        var command = InterviewValidatorCommands.ValidCreate() with { Notes = null };
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    public void Notes_AtMaximumLength_PassesUpTo5000(int length, bool expectedValid)
    {
        var command = InterviewValidatorCommands.ValidCreate() with { Notes = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.Notes);
    }
}