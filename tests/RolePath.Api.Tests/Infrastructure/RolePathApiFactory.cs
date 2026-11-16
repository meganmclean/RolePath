using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace RolePath.Api.Tests.Infrastructure;

public sealed class RolePathApiFactory : WebApplicationFactory<Program>
{
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly string _publicKeyPath;

    public RolePathApiFactory()
    {
        _publicKeyPath = Path.GetTempFileName();

        File.WriteAllText(
            _publicKeyPath,
            _rsa.ExportRSAPublicKeyPem());
    }

    public SigningCredentials CreateSigningCredentials()
    {
        return new SigningCredentials(
            new RsaSecurityKey(_rsa),
            SecurityAlgorithms.RsaSha256);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "RolePath.Web",
                    ["Jwt:Audience"] = "RolePath.Api",
                    ["Jwt:PublicKeyPath"] = _publicKeyPath
                });
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            base.Dispose(disposing);

            _rsa.Dispose();
            File.Delete(_publicKeyPath);
        }
        else
        {
            base.Dispose(disposing);
        }
    }
}