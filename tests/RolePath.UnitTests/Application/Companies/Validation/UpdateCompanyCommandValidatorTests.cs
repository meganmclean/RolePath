using FluentValidation.TestHelper;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Validation;
using RolePath.Tests.Shared;
using RolePath.Tests.Shared.TestData;
using RolePath.UnitTests.Infrastructure;

namespace RolePath.UnitTests.Application.Companies.Validation;

public class UpdateCompanyCommandValidatorTests
{
    private readonly UpdateCompanyCommandValidator _validator = new();
    
    [Fact]
    public void Command_WhenValid_Passes()
    {
        var command = CompanyCommands.ValidUpdate();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Fact]
    public void Name_WhenEmpty_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with {Name = ""};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Name_WhenTooLong_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with {Name = new string('a', 151)}; 
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void WebsiteUrl_WhenNull_Passes()
    {
        var command = CompanyCommands.ValidUpdate();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Fact]
    public void WebsiteUrl_WhenEmpty_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with {WebsiteUrl = ""};
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }

    [Fact]
    public void WebsiteUrl_WhenNotValidHttpUrl_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with {WebsiteUrl = "ftp://example.com"};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(2048, true)]
    [InlineData(2049, false)]
    [InlineData(2060, false)]
    public void WebsiteUrl_AtMaximumLength_PassesUpTo2048(int length, bool expectedValid)
    {
        var command = CompanyCommands.ValidUpdate() with {WebsiteUrl = "https://example.com/".PadRight(length, 'a')};
        var result = _validator.TestValidate(command);
        ValidationAssert.AssertResult(result, nameof(UpdateCompanyCommand.WebsiteUrl),  expectedValid);
    }
    
    [Fact]
    public void Location_WhenTooLong_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with {Location = new string('a', 201)};
        
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Location);
    }
    
    [Fact]
    public void Notes_WhenTooLong_Fails()
    {
        var command = CompanyCommands.ValidUpdate() with { Notes = new string('s', 2001) };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Notes);
    }
}