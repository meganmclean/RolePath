using Microsoft.Extensions.Options;

namespace RolePath.Application.Common.Time;

public sealed class UserClock : IUserClock
{
    private readonly TimeProvider _timeProvider;
    private readonly IUserTimeZoneSource _source;
    private readonly TimeZoneInfo _fallback;

    public UserClock(TimeProvider timeProvider, IUserTimeZoneSource source, IOptions<UserClockOptions> options)
    {
        _timeProvider = timeProvider;
        _source = source;
        _fallback = TimeZoneInfo.FindSystemTimeZoneById(options.Value.DefaultTimeZoneId);
    }

    public TimeZoneInfo TimeZone => UserTimeZones.ResolveOrDefault(_source.TimeZoneId, _fallback);
    
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), TimeZone).DateTime);
}