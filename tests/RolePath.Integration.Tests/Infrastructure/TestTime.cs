using Microsoft.Extensions.Time.Testing;
using RolePath.Tests.Shared.Infrastructure;

namespace RolePath.Integration.Tests.Infrastructure;

/// <summary>
/// Fixed clocks for service tests. Create one per test class instance.
/// </summary>
internal sealed class TestTime
{
    // 02:00 UTC is 10:00 in Perth, so the same calendar date in both zones.
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 2, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2026, 12, 9);
    public static DateTime NowUtc => Now.UtcDateTime;

    public FakeTimeProvider Provider { get; } = new(Now);
    public FixedUserClock Clock { get; } = new(Today);
}