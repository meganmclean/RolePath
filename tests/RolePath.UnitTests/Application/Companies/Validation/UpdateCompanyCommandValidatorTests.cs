using FluentValidation.TestHelper;
using RolePath.Application.Companies.Validation;

namespace RolePath.UnitTests.Application.Companies.Validation;

public class UpdateCompanyCommandValidatorTests
{
    private readonly UpdateCompanyCommandValidator _validator = new();
    
    [Fact]
    public void ValidCommand_ShouldNotHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Fact]
    public void Name_WhenEmpty_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {Name = ""};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Name_WhenTooLong_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {Name = new string('a', 151)}; 
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void WebsiteUrl_WhenNull_ShouldNotHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Fact]
    public void WebsiteUrl_WhenEmpty_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {WebsiteUrl = ""};
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }

    [Fact]
    public void WebsiteUrl_WhenInvalid_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {WebsiteUrl = "ftp://example.com"};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }

    [Fact]
    public void WebsiteUrl_WhenTooLong_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {WebsiteUrl = new string('a', 2049)};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }
    
    [Fact]
    public void Location_WhenTooLong_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with {Location = new string('a', 201)};
        
        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Location);
    }
    
    [Fact]
    public void Notes_WhenTooLong_ShouldHaveValidationError()
    {
        var command = CompanyCommandFactory.CreateValidUpdateCommand() with { Notes = new string('s', 2001) };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Notes);
    }
}