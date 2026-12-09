using FluentAssertions;
using RolePath.Application.Common.Time;

namespace RolePath.UnitTests.Application.Common.Time;

public class UserTimeZoneTests
{
    private readonly string _fallbackTimeZoneId ="Europe/London";
    
    [Fact]
    public void TryResolve_WithIanaId_ReturnsZone()
    {
        var found = UserTimeZones.TryResolve("Australia/Perth", out var zone);

        found.Should().BeTrue();
        zone!.Id.Should().Be("Australia/Perth");
    }

    [Fact]
    public void TryResolve_WithWindowsId_ReturnsFalse()
    {
        var found = UserTimeZones.TryResolve("W. Australia Standard Time", out _);

        found.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Bert")]
    [InlineData("Mars/Olympus_Mons")]
    public void TryResolve_WithMissingOrUnknownId_ReturnsFalse(string? id)
    {
        var found = UserTimeZones.TryResolve(id, out _);
        
        found.Should().BeFalse();
    }

    [Fact]
    public void ResolveOrDefault_WithValidId_ReturnsThatZone()
    {
        var fallback = TimeZoneInfo.FindSystemTimeZoneById(_fallbackTimeZoneId);
        
        var zone = UserTimeZones.ResolveOrDefault("Australia/Perth", fallback);
        
        zone.Id.Should().Be("Australia/Perth");
    }

    [Fact]
    public void ResolveOrDefault_WithUnknownId_ReturnsFallback()
    {
        var fallback = TimeZoneInfo.FindSystemTimeZoneById(_fallbackTimeZoneId);
        
        var zone = UserTimeZones.ResolveOrDefault("Perth, WA", fallback);
        
        zone.Id.Should().Be(_fallbackTimeZoneId);
    }
}