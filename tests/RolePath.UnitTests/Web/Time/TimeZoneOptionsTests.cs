using FluentAssertions;
using RolePath.Application.Common.Time;
using RolePath.Web.Time;

namespace RolePath.UnitTests.Web.Time;

public class TimeZoneOptionsTests
{
    [Fact]
    public void All_EveryOption_ResolvesAsIanaZone()
    {
        TimeZoneOptions.All.Should().NotBeEmpty()
            .And.AllSatisfy(option =>
                UserTimeZones.TryResolve(option.Id, out _)
                    .Should().BeTrue($"'{option.Id}' is offered in the time zone dropdown"));
    }

    [Fact]
    public void All_ContainsPerth()
    {
        TimeZoneOptions.All.Should().Contain(option => option.Id == "Australia/Perth");
    }

    [Fact]
    public void All_HasNoDuplicateIds()
    {
        TimeZoneOptions.All
            .Select(option => option.Id)
            .Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ForUser_WithNoStoredZone_ReturnsAll()
    {
        var options = TimeZoneOptions.ForUser(null);

        options.Should().HaveCount(TimeZoneOptions.All.Count);
    }

    [Fact]
    public void ForUser_WithListedZone_ReturnsAll()
    {
        var options = TimeZoneOptions.ForUser("Australia/Perth");

        options.Should().HaveCount(TimeZoneOptions.All.Count);
    }

    [Fact]
    public void ForUser_WithUnknownZone_ReturnsAll()
    {
        var options = TimeZoneOptions.ForUser("Mars/Olympus_Mons");

        options.Should().HaveCount(TimeZoneOptions.All.Count);
    }
}