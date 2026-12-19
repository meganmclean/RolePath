using FluentValidation.TestHelper;
using RolePath.Application.Interviews.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.TestData;

namespace RolePath.UnitTests.Application.Interviews;

public class CreateInterviewCommandValidatorTests
{
    private readonly CreateInterviewCommandValidator _validator = new();

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var command = InterviewCommands.ValidCreate();
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void JobTitle_WhenEmpty_Fails()
    {
        var command = InterviewCommands.ValidCreate() with {JobApplicationId = Guid.Empty};
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void InterviewType_WhenInvalid_Fails()
    {
        var command = InterviewCommands.ValidCreate() with { InterviewType = (InterviewType)99 };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void ScheduledStartUtc_WhenUtc_Passes()
    {
        var command = InterviewCommands.ValidCreate() with
        {
            ScheduledStartUtc = new DateTime(2026, 12, 20, 1, 0, 0, DateTimeKind.Utc)
        };
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void ScheduledStartUtc_WhenInvalidDateTimeKind_Fails(DateTimeKind kind)
    {
        var command = InterviewCommands.ValidCreate() with
        {
            ScheduledStartUtc = new DateTime(2026, 12, 20, 1, 0, 0, kind)
        };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void DurationMinutes_WhenNull_Passes()
    {
        var command = InterviewCommands.ValidCreate() with {DurationMinutes = null};
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(480, true)]
    [InlineData(481, false)]
    public void DurationMinutes_AtLengthLimits_PassesFrom1To150(int length, bool expectedValid)
    {
        var command = InterviewCommands.ValidCreate() with {DurationMinutes = length};
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void Interviewer_WhenNull_Passes()
    {
        var command = InterviewCommands.ValidCreate() with {Interviewer = null};
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void Interviewer_AtMaximumLength_PassesUpTo200(int length, bool expectedValid)
    {
        var command = InterviewCommands.ValidCreate() with { Interviewer = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void LocationOrMeetingUrl_WhenNull_Passes()
    {
        var command = InterviewCommands.ValidCreate() with {LocationOrMeetingUrl = null};
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }


    [Theory]
    [InlineData(2048, true)]
    [InlineData(2049, false)]
    public void LocationOrMeetingUrl_AtMaximumLength_PassesUpTo2048(int length, bool expectedValid)
    {
        var command = InterviewCommands.ValidCreate() with { LocationOrMeetingUrl = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void Notes_WhenNull_Passes()
    {
        var command = InterviewCommands.ValidCreate() with {Notes = null};
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();

    }

    [Theory]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    public void Notes_AtMaximumLength_PassesUpTo5000(int length, bool expectedValid)
    {
        var command = InterviewCommands.ValidCreate() with { Notes = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrors();
    }
}