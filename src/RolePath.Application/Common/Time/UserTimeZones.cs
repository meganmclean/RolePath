using System.Diagnostics.CodeAnalysis;

namespace RolePath.Application.Common.Time;

public static class UserTimeZones
{
    public const string ClaimType = "zoneinfo";

    public static bool TryResolve(string? id, [NotNullWhen(true)] out TimeZoneInfo? zone)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            zone = null;
            return false;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out zone) && zone.HasIanaId)
            return true;

        zone = null;
        return false;
    }

    public static TimeZoneInfo ResolveOrDefault(string? id, TimeZoneInfo fallback) =>
        TryResolve(id, out var zone) ? zone : fallback;
}