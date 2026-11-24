using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Validation;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class UpdateJobApplicationCommandValidatorTests
{
    private readonly UpdateJobApplicationCommandValidator _validator = new();

    [Fact]
    public void WhenVersionIsEmpty_ValidationFails()
    {
        var command = JobApplicationCommandFactory.UpdateCommand() with { Version = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Version);
        
    }
}