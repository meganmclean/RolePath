using System.Net.Http.Headers;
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

internal sealed class RolePathApiFactory : WebApplicationFactory<Program>
{
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly string _publicKeyPath;
    private readonly SqliteTestDatabase _database = new();
    private readonly TimeProvider? _timeProvider;
    
    private RolePathApiFactory(TimeProvider? timeProvider)
    {
        _timeProvider = timeProvider;
        
        _publicKeyPath = Path.GetTempFileName();

        File.WriteAllText(
            _publicKeyPath,
            _rsa.ExportRSAPublicKeyPem());
    }

    public static async Task<RolePathApiFactory> CreateAsync(TimeProvider? timeProvider = null)
    {
        var factory = new RolePathApiFactory(timeProvider);
        await factory.InitialiseDatabaseAsync();
        
        return factory;
    }
    
    private async Task InitialiseDatabaseAsync()
    {
        using var scope = Services.CreateScope();
    
        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
    
        await context.Database.MigrateAsync();
    }

    public HttpClient CreateAuthenticatedClient(string userId, string? timeZoneId = null)
    {
        var client = CreateClient();

        var token = TestTokenGenerator.Generate(CreateSigningCredentials(), userId, timeZoneId: timeZoneId);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    public SigningCredentials CreateSigningCredentials()
    {
        return new SigningCredentials(new RsaSecurityKey(_rsa), SecurityAlgorithms.RsaSha256);
    }

    public async Task SeedAsync(params object[] entities)
    {
        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    public async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        return await query(context);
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
                    ["Jwt:PublicKeyPath"] = _publicKeyPath,
                    ["UserClock:DefaultTimeZoneId"] = "Europe/London"
                });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

            services.RemoveAll<
                IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(_database.Connection));

            if (_timeProvider is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(_timeProvider);
            }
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
