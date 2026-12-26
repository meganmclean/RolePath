using FluentAssertions;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Web.Formatting;

namespace RolePath.UnitTests.Web.Formatting;

public class UserTimeExtensionsTests
{
    [Fact]
    public void ToUtc_ConvertsUsersLocalTimeToUtc()
    {
        var clock = new FixedUserClock(new DateOnly(2026, 12, 20), timeZoneId: "America/New_York");

        var utc = clock.ToUtc(new DateOnly(2026, 12, 20), new TimeOnly(21, 30));

        utc.Should().Be(new DateTime(2026, 12, 21, 2, 30, 0, DateTimeKind.Utc));
        utc.Kind.Should().Be(DateTimeKind.Utc);
    }
}