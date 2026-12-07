using FluentValidation.TestHelper;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Validation;
using RolePath.Tests.Shared;
using RolePath.Tests.Shared.TestData;
using RolePath.UnitTests.Infrastructure;

namespace RolePath.UnitTests.Application.Companies.Validation;

public class CreateCompanyCommandValidatorTests
{
    private readonly CreateCompanyCommandValidator _validator = new();

    [Fact]
    public void ValidCommand_ShouldNotHaveValidationErrors()
    {
        var command = CompanyCommands.ValidCreate();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Name_WhenNullOrWhitespace_ShouldHaveValidationError(string? name)
    {
        var command = CompanyCommands.ValidCreate() with {Name = name};
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(" A ")]
    [InlineData("   ")]
    public void Name_WhenTrimmedLengthIsInvalid_ShouldHaveValidationError(string name)
    {
        var command = CompanyCommands.ValidCreate() with {Name = name};
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(150, true)]
    [InlineData(151, false)]
    public void Name_WhenLengthThatIsOutsideAllowedRange_ShouldHaveValidationError(int length, bool expectedValid)
    {
        var command = CompanyCommands.ValidCreate() with {Name = new string('a', length)}; 
        
        var result = _validator.TestValidate(command);
        
        ValidationAssert.AssertResult(result, nameof(CreateCompanyCommand.Name), expectedValid);
    }

    [Fact]
    public void WebsiteUrl_WhenNull_ShouldNotHaveValidationError()
    {
        var command = CompanyCommands.ValidCreate() with {WebsiteUrl = null};
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void WebsiteUrl_WhenEmptyOrWhitespace_ShouldHaveValidationError(string url)
    {
        var command = CompanyCommands.ValidCreate() with {WebsiteUrl = url};
        
        var result = _validator.TestValidate(command);
        
        result.ShouldHaveValidationErrorFor(x => x.WebsiteUrl);
    }

    [Theory]
    [InlineData(2048, true)]
    [InlineData(2049, false)]
    public void WebsiteUrl_ShouldRespectMaximumLength(int length, bool expectedValid)
    {
        const string prefix = "https://example.com/";
        var url = prefix.PadRight(length, 'a');

        var command = CompanyCommands.ValidCreate() with {WebsiteUrl = url};
        
        var result = _validator.TestValidate(command);
        
        ValidationAssert.AssertResult(result, nameof(CreateCompanyCommand.WebsiteUrl), expectedValid);
    }

    [Theory]
    [InlineData("http://example.com", true)]
    [InlineData("https://example.com", true)]
    [InlineData("http://192.168.0.1", true)]
    [InlineData("ftp://ftp.example.com", false)]
    [InlineData("example.com", false)]
    [InlineData("./src", false)]
    [InlineData("Bert", false)]
    public void WebsiteUrl_WhenNotAValidHttpHttpsUrl_ShouldHaveValidationError(string url, bool expectedValid)
    {
        var command = CompanyCommands.ValidCreate() with {WebsiteUrl = url};
        var result = _validator.TestValidate(command);
        ValidationAssert.AssertResult(result, nameof(CreateCompanyCommand.WebsiteUrl), expectedValid);
    }

    [Fact]
    public void Location_WhenNull_ShouldNotHaveValidationError()
    {
        var command = CompanyCommands.ValidCreate() with {Location = null};
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
    
    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void Location_ShouldRespectMaximumLength(int length, bool expectedValid)
    {
        var address = "21 Test St Testville";
        var location = address.PadRight(length, 'a');

        var command = CompanyCommands.ValidCreate() with {Location = location};
        
        var result = _validator.TestValidate(command);
        
        ValidationAssert.AssertResult(result, nameof(CreateCompanyCommand.Location),  expectedValid);
    }

    [Fact]
    public void Notes_WhenNull_ShouldNotHaveValidationError()
    {
        var command = CompanyCommands.ValidCreate() with {Notes = null};
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void Notes_ShouldRespectMaximumLength(int length, bool expectedValid)
    {
        var notes = new string('s', length);

        var command = CompanyCommands.ValidCreate() with { Notes = notes };
        var result = _validator.TestValidate(command);
        
        ValidationAssert.AssertResult(result, nameof(CreateCompanyCommand.Notes), expectedValid);
    }
    
    
}