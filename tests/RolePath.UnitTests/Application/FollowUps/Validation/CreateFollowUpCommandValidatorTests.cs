using FluentValidation.TestHelper;
using RolePath.Application.FollowUps.Validation;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.FollowUps.Validation;

public class CreateFollowUpCommandValidatorTests
{
    private readonly CreateFollowUpCommandValidator _validator = new();

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var command = FollowUpValidatorCommands.ValidCreate();
        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Title_WhenEmptyOrWhitespace_FailsAsRequired(string title)
    {
        var command = FollowUpValidatorCommands.ValidCreate() with { Title = title };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Title)
            .WithErrorMessage("Title is required.");
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" a ")]
    public void Title_WhenTrimmedLengthTooShort_Fails(string title)
    {
        var command = FollowUpValidatorCommands.ValidCreate() with { Title = title };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(150, true)]
    [InlineData(151, false)]
    public void Title_AtLengthLimits_PassesFrom2To150(int length, bool expectedValid)
    {
        var command = FollowUpValidatorCommands.ValidCreate() with { Title = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void Description_AtMaximumLength_PassesUpTo2000(int length, bool expectedValid)
    {
        var command = FollowUpValidatorCommands.ValidCreate() with { Description = new string('a', length) };
        var result = _validator.TestValidate(command);

        if (expectedValid)
            result.ShouldNotHaveAnyValidationErrors();
        else
            result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void DueOn_WhenMissing_Fails()
    {
        var command = FollowUpValidatorCommands.ValidCreate() with { DueOn = default };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.DueOn);
    }
}