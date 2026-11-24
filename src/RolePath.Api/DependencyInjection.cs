using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RolePath.Api.Configuration;
using RolePath.Api.ExceptionHandling;
using RolePath.Application;
using RolePath.Application.Companies;
using RolePath.Application.JobApplications;
using RolePath.Infrastructure;
using RolePath.Infrastructure.Services;

namespace RolePath.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddApplication();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IJobApplicationService, JobApplicationService>();
        
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        services.AddHttpLogging(options =>
        {
            options.LoggingFields =
                HttpLoggingFields.RequestMethod |
                HttpLoggingFields.RequestPath |
                HttpLoggingFields.ResponseStatusCode |
                HttpLoggingFields.Duration;

            options.CombineLogs = true;
        });

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(options =>
                    !string.IsNullOrWhiteSpace(options.Issuer) &&
                    !string.IsNullOrWhiteSpace(options.Audience) &&
                    !string.IsNullOrWhiteSpace(options.PublicKeyPath),
                "Jwt issuer, audience and public key path are required.")
            .ValidateOnStart();

        AddAuthentication(services, configuration);

        return services;
    }

    private static void AddAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var keyPath = jwtOptions.Value.PublicKeyPath;
                var issuer = jwtOptions.Value.Issuer;
                var audience = jwtOptions.Value.Audience;

                var keyPem = File.ReadAllText(keyPath);

                using var rsa = RSA.Create();
                rsa.ImportFromPem(keyPem);

                var publicKey = new RsaSecurityKey(rsa.ExportParameters(false));

                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,

                    ValidateAudience = true,
                    ValidAudience = audience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = publicKey,

                    RequireSignedTokens = true,
                    ValidAlgorithms =
                    [
                        SecurityAlgorithms.RsaSha256
                    ],

                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var userId = context.Principal?.FindFirstValue("sub");
                        if (string.IsNullOrWhiteSpace(userId))
                            context.Fail("Token does not contain a valid subject.");
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
    }
}