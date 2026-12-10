using RolePath.Application.Common.Time;

namespace RolePath.Api.Time;

public sealed class HttpContextUserTimeZoneSource : IUserTimeZoneSource
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextUserTimeZoneSource(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? TimeZoneId => _httpContextAccessor.HttpContext?.User.FindFirst(UserTimeZones.ClaimType)?.Value;
}