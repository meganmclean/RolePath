using RolePath.Application.Companies;
using FluentAssertions; 

namespace RolePath.UnitTests.Application.Companies;

public class CompanyNameNormaliserTests
{
    [Theory]
    [InlineData(" Bert", "BERT")]
    [InlineData("Fred ", "FRED")]
    [InlineData(" Bob ", "BOB")]
    [InlineData("Joe  Bloggs", "JOE  BLOGGS")]
    public void Normalise_ShouldTrimWhitespaceAndConvertToUppercase(string name, string expected)
    {
        var normalised = CompanyNameNormaliser.Normalise(name);
        normalised.Should().Be(expected);
    }
}