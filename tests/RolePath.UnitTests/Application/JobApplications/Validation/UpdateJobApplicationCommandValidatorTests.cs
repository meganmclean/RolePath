using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Validation;
using RolePath.Tests.Shared.TestData;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class UpdateJobApplicationCommandValidatorTests
{
    private readonly UpdateJobApplicationCommandValidator _validator = new();

    [Fact]
    public void WhenVersionIsEmpty_ValidationFails()
    {
        var command = JobApplicationCommands.ValidUpdate() with { Version = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Version);
        
    }
}