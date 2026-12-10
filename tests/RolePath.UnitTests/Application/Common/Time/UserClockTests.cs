using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RolePath.Application.Common.Time;

namespace RolePath.UnitTests.Application.Common.Time;

public class UserClockTests
{
    private static readonly DateTimeOffset LateEveningUtc = new(2026, 12, 8, 23, 30, 0, TimeSpan.Zero);
    private const string FallbackZoneId = "Europe/London";

    private readonly IUserTimeZoneSource _source = Substitute.For<IUserTimeZoneSource>();

    [Fact]
    public void Today_WithPerthZone_UsesPerthDate()
    {
        _source.TimeZoneId.Returns("Australia/Perth");

        CreateClock().Today.Should().Be(new DateOnly(2026, 12, 9));
    }

    [Fact]
    public void Today_WithNoZone_UsesFallbackDate()
    {
        _source.TimeZoneId.Returns((string?)null);
        
        CreateClock().Today.Should().Be(new DateOnly(2026, 12, 8));
    }

    [Fact]
    public void TimeZone_WithUnknownZone_UsesFallback()
    {
        _source.TimeZoneId.Returns("Mars/Olympus_Mons");
        
        CreateClock().TimeZone.Id.Should().Be(FallbackZoneId);
    }

    [Fact]
    public void Today_WhenZoneIsSetAfterCreation_UsesNewZone()
    {
        _source.TimeZoneId.Returns((string?)null);
        var clock = CreateClock();
        
        _source.TimeZoneId.Returns("Australia/Perth");
        
        clock.Today.Should().Be(new DateOnly(2026, 12, 9));
    }

    private UserClock CreateClock() => new(
        new FakeTimeProvider(LateEveningUtc), 
        _source,
        Options.Create(new UserClockOptions { DefaultTimeZoneId = FallbackZoneId }));
}