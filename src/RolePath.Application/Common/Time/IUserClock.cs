namespace RolePath.Application.Common.Time;

public interface IUserClock
{
    TimeZoneInfo TimeZone { get; }
    DateOnly Today { get; }
}