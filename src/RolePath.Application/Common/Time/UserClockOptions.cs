namespace RolePath.Application.Common.Time;

public sealed class UserClockOptions
{
    public const string SectionName = "UserClock";

    public string DefaultTimeZoneId { get; set; } = string.Empty;
}