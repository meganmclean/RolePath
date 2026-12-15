using RolePath.Application.Common.Time;

namespace RolePath.Web.Formatting;

public static class UserTimeExtensions
{
    public static DateTime ToUserTime(this IUserClock clock, DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, clock.TimeZone);
}