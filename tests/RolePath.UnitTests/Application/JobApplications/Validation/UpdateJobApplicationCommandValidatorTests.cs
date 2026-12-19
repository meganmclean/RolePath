using FluentValidation.TestHelper;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Validation;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.UnitTests.TestData;

namespace RolePath.UnitTests.Application.JobApplications.Validation;

public class UpdateJobApplicationCommandValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    private readonly FixedUserClock _clock = new(Today);
    private readonly UpdateJobApplicationCommandValidator _validator;

    public UpdateJobApplicationCommandValidatorTests()
    {
        _validator = new UpdateJobApplicationCommandValidator(_clock);
    }

    [Fact]
    public void Command_WhenValid_Passes()
    {
        var result = _validator.TestValidate(JobApplicationValidatorCommands.ValidUpdate());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Version_WhenEmpty_Fails()
    {
        var command = JobApplicationValidatorCommands.ValidUpdate() with { Version = Guid.Empty };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Version);
    }

    // The detail rules are covered in full by CreateJobApplicationCommandValidatorTests.
    // This theory only checks that Update inherits them (regression test for A1).
    public static TheoryData<string, UpdateJobApplicationCommand> InvalidDetails => new()
    {
        {
            nameof(UpdateJobApplicationCommand.CompanyId),
            JobApplicationValidatorCommands.ValidUpdate() with { CompanyId = Guid.Empty }
        },

        {
            nameof(UpdateJobApplicationCommand.JobTitle),
            JobApplicationValidatorCommands.ValidUpdate() with { JobTitle = "" }
        },

        {
            nameof(UpdateJobApplicationCommand.JobUrl),
            JobApplicationValidatorCommands.ValidUpdate() with { JobUrl = "javascript:alert(1)" }
        },

        {
            nameof(UpdateJobApplicationCommand.SalaryMax),
            JobApplicationValidatorCommands.ValidUpdate() with
            {
                SalaryMin = 120_000, SalaryMax = 100_000, SalaryCurrency = "AUD", SalaryPeriod = SalaryPeriod.Annual
            }
        },
    };

    [Theory]
    [MemberData(nameof(InvalidDetails))]
    public void Details_WhenInvalid_Fails(string property, UpdateJobApplicationCommand command)
    {
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(property);
    }
}