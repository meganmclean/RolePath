using RolePath.Application.Common.Time;

namespace RolePath.Web.Time;

public sealed record TimeZoneOption(string Id, string DisplayName);

public static class TimeZoneOptions
{
    public static IReadOnlyList<TimeZoneOption> All { get; } = Build();

    public static IReadOnlyList<TimeZoneOption> ForUser(string? storedId)
    {
        if (!UserTimeZones.TryResolve(storedId, out var zone) || All.Any(option => option.Id == zone.Id))
            return All;

        return [new TimeZoneOption(zone.Id, zone.DisplayName), .. All];
    }
    
    private static TimeZoneOption[] Build()
    {
        var options = new List<TimeZoneOption>();

        foreach (var systemZone in TimeZoneInfo.GetSystemTimeZones())
        {
            if (UserTimeZones.TryResolve(ToIanaId(systemZone), out var zone))
                options.Add(new TimeZoneOption(zone.Id, systemZone.DisplayName));
        }

        return options
            .DistinctBy(option => option.Id)
            .ToArray();
    }

    private static string? ToIanaId(TimeZoneInfo systemZone)
    {
        if (systemZone.HasIanaId)
            return systemZone.Id;

        return TimeZoneInfo.TryConvertWindowsIdToIanaId(systemZone.Id, out var ianaId)
            ? ianaId
            : null;
    }
}