using System.Security.Claims;
using RolePath.Application.Common.Time;

namespace RolePath.Web.Time;

public sealed class CircuitUserTimeZoneSource : IUserTimeZoneSource
{
    public string? TimeZoneId { get; private set; }

    public void SetFrom(ClaimsPrincipal user) =>
        TimeZoneId = user.FindFirstValue(UserTimeZones.ClaimType);

}