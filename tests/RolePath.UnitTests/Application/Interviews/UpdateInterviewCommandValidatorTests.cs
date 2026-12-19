using FluentValidation.TestHelper;
using RolePath.Application.Interviews.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.TestData;

namespace RolePath.UnitTests.Application.Interviews;

public class UpdateInterviewCommandValidatorTests
{
    private readonly UpdateInterviewCommandValidator _validator = new();

    [Fact]
    public void InterviewType_WhenInvalid_Fails()
    {
        var command = InterviewCommands.ValidUpdate() with { InterviewStatus = (InterviewStatus)99 };
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrors();
    }
}