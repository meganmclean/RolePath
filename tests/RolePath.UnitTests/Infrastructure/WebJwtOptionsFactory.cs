using RolePath.Web.Configuration;

namespace RolePath.UnitTests.Infrastructure;

internal static class WebJwtOptionsFactory
{
    public static JwtOptions Create() => new()
    {
        Issuer = "RolePath.Web",
        Audience = "RolePath.Api",
        LifetimeMinutes = 5
    };
}