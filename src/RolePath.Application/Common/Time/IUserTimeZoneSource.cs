namespace RolePath.Application.Common.Time;

public interface IUserTimeZoneSource
{
    string? TimeZoneId { get; }
}