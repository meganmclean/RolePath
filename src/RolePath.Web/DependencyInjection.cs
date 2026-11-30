using System.Security.Cryptography;
using FluentValidation;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using MudBlazor.Services;
using RolePath.Application;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Validation;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Validation;
using RolePath.Infrastructure;
using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Authentication;
using RolePath.Web.Components.Account;
using RolePath.Web.Configuration;

namespace RolePath.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddWeb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddMudServices();

        services.AddApplication();
        services.AddInfrastructure(configuration);
        
        services.AddCascadingAuthenticationState();
        services.AddScoped<IdentityRedirectManager>();
        services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddIdentityCookies();

        services.AddScoped<AuthenticatedApiRequestFactory>();

        services.AddDatabaseDeveloperPageExceptionFilter();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = true;
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        var jwt = configuration.GetRequiredSection(JwtOptions.SectionName).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("JWT configuration section is not configured.");

        services.AddSingleton<RSA>(_ =>
        {
            var privateKeyPath = jwt.PrivateKeyPath;

            var privateKeyPem = File.ReadAllText(privateKeyPath);

            var rsa = RSA.Create();

            try
            {
                rsa.ImportFromPem(privateKeyPem);
                return rsa;
            }
            catch
            {
                rsa.Dispose();
                throw;
            }
        });

        services.AddSingleton(sp =>
        {
            var rsa = sp.GetRequiredService<RSA>();

            return new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);
        });

        services.AddSingleton<IDelegatedTokenService, DelegatedTokenService>();

        services.AddSingleton<IApiCallRunner, ApiCallRunner>();
        
        var baseUrl = configuration["RolePathApi:BaseUrl"]
                      ?? throw new InvalidOperationException("RolePath API base URL is not configured.");

        services.AddHttpClient<ICompanyApiClient, CompanyApiClient>(client => client.BaseAddress = new Uri(baseUrl));
        services.AddHttpClient<IJobApplicationApiClient, JobApplicationApiClient>(client => client.BaseAddress = new Uri(baseUrl));

        return services;
    }
}