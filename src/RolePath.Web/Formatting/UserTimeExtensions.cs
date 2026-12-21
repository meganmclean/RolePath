using RolePath.Application.Common.Time;

namespace RolePath.Web.Formatting;

public static class UserTimeExtensions
{
    public static DateTime ToUserTime(this IUserClock clock, DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, clock.TimeZone);

    public static DateOnly ToUserDate(this IUserClock clock, DateTime utc) =>
        DateOnly.FromDateTime(clock.ToUserTime(utc));

    public static DateTime ToUtc(this IUserClock clock, DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), clock.TimeZone);

}