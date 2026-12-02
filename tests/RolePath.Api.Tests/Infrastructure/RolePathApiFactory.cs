
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Api.Tests.Infrastructure;

public sealed class RolePathApiFactory : WebApplicationFactory<Program>
{
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly string _publicKeyPath;
    private readonly SqliteTestDatabase _database = new();

    public RolePathApiFactory()
    {
        _publicKeyPath = Path.GetTempFileName();

        File.WriteAllText(
            _publicKeyPath,
            _rsa.ExportRSAPublicKeyPem());
    }

    public SigningCredentials CreateSigningCredentials()
    {
        return new SigningCredentials(new RsaSecurityKey(_rsa), SecurityAlgorithms.RsaSha256);
    }

    public async Task InitialiseDatabaseAsync()
    {
        using var scope = Services.CreateScope();
    
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
    
        await context.Database.EnsureCreatedAsync();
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

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

            services.RemoveAll<
                IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(_database.Connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                _database.Dispose();
                _rsa.Dispose();
                File.Delete(_publicKeyPath);
            }
        }
        else
        {
            base.Dispose(disposing);
        }
    }
}
