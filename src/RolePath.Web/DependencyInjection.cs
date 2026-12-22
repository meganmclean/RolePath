using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MudBlazor.Services;
using RolePath.Application;
using RolePath.Infrastructure;
using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.FollowUps;
using RolePath.Web.ApiClients.Interviews;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Authentication;
using RolePath.Web.Components.Account;
using RolePath.Web.Configuration;
using RolePath.Web.Time;

namespace RolePath.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddWeb(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddMudServices();

        services.AddApplication();
        services.AddUserClock<CircuitUserTimeZoneSource>();
        services.AddScoped<CircuitHandler, UserTimeZoneCircuitHandler>();

        services.AddPersistence(configuration, environment.ContentRootPath);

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

        // ApplicationDbContext is registered for Identity stores only; business data goes through the API, §3.4
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<RolePathUserClaimsPrincipalFactory>();

        services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.Issuer) &&
                !string.IsNullOrWhiteSpace(options.Audience) &&
                !string.IsNullOrWhiteSpace(options.PrivateKeyPath) &&
                options.LifetimeMinutes is > 0 and <= 5, "Failed to validate JwtOptions.")
            .ValidateOnStart();

        services.AddSingleton<RSA>(sp =>
        {
            var privateKeyPath = sp.GetRequiredService<IOptions<JwtOptions>>().Value.PrivateKeyPath;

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
        services.AddHttpClient<IJobApplicationApiClient, JobApplicationApiClient>(client =>
            client.BaseAddress = new Uri(baseUrl));
        services.AddHttpClient<IInterviewApiClient, InterviewApiClient>(client =>
            client.BaseAddress = new Uri(baseUrl));
        services.AddHttpClient<IFollowUpApiClient, FollowUpApiClient>(client => client.BaseAddress = new Uri(baseUrl));

        return services;
    }
}