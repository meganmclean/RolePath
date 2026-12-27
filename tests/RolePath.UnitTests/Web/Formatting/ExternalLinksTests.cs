using FluentAssertions;
using RolePath.Web.Formatting;

namespace RolePath.UnitTests.Web.Formatting;

public class ExternalLinksTests
{
    [Theory]
    [InlineData("http://example.com", true)]
    [InlineData("https://example.com", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("21 Test boulevard", false)]
    [InlineData("/meeting/room", false)]
    [InlineData("ftp://example.com", false)]
    [InlineData(null, false)]
    public void IsHttpUrl_ReturnsTrueOnlyForAbsoluteHttpOrHttpsUrls(string? url, bool expected)
    {
        ExternalLinks.IsHttpUrl(url).Should().Be(expected);
    }
}