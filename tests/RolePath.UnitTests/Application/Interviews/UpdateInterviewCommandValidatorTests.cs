using FluentValidation.TestHelper;
using RolePath.Application.Interviews.Validation;
using RolePath.Domain.Enums;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.Interviews;

public class UpdateInterviewCommandValidatorTests
{
    private readonly UpdateInterviewCommandValidator _validator = new();

    [Fact]
    public void Status_WhenInvalid_Fails()
    {
        var command = InterviewValidatorCommands.ValidUpdate() with { Status = (InterviewStatus)99 };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Status);
    }
}