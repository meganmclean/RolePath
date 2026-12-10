using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RolePath.Api.Configuration;
using RolePath.Api.ExceptionHandling;
using RolePath.Api.Time;
using RolePath.Application;
using RolePath.Application.Common;
using RolePath.Infrastructure;

namespace RolePath.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddPersistence(configuration, environment.ContentRootPath);
        services.AddBusinessServices();
        services.AddApplication();

        services.AddHttpContextAccessor();
        services.AddUserClock<HttpContextUserTimeZoneSource>();
        
        services.AddOpenApi();

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(allowIntegerValues: false)));

        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;

                // Correlation id for every error (SEC-06). The default writer usually adds it;
                // TryAdd keeps that value and only fills the gap if it's missing.
                problem.Extensions.TryAdd("traceId", Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

                // Only add a code where nobody set one. Never override the handler's.
                problem.Extensions.TryAdd("code", DefaultCode(problem));
            };
        });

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

        AddAuthentication(services);

        return services;
    }

    private static void AddAuthentication(IServiceCollection services)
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
    
    private static string DefaultCode(ProblemDetails problem) => problem switch
    {
        HttpValidationProblemDetails => ApiErrorCodes.ValidationFailed,
        {Status: StatusCodes.Status401Unauthorized } => ApiErrorCodes.Unauthenticated,
        {Status: StatusCodes.Status403Forbidden } => ApiErrorCodes.Forbidden,
        {Status: StatusCodes.Status404NotFound } => ApiErrorCodes.NotFound,
        {Status: >= 500 } => ApiErrorCodes.UnexpectedError,
        _ => ApiErrorCodes.InvalidRequest
    };
}