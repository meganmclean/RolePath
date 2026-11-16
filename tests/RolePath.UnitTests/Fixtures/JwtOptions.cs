using RolePath.Domain.Configuration;

namespace RolePath.UnitTests.Fixtures;

public static class JwtOptions
{
    public static Jwt Create()
    {
        return new Jwt
        {
            Issuer = "RolePath.Web",
            Audience = "RolePath.Api",
            LifetimeMinutes = 5,
            PrivateKeyPath = "C:/Users/Bert/.rolepath/keys/jwt-private.pem",
            PublicKeyPath = "C:/Users/Bert/.rolepath/keys/jwt-public.pem"
        };
    }
}