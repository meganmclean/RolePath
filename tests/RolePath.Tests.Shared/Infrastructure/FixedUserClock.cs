using RolePath.Application.Common.Time;

namespace RolePath.Tests.Shared.Infrastructure;

public sealed class FixedUserClock : IUserClock
{
    public FixedUserClock(DateOnly today, string timeZoneId = "Australia/Perth")
    {
        Today = today;
        TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }
    
    public TimeZoneInfo TimeZone { get; }
    public DateOnly Today { get; set; }
}