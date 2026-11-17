using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.IdentityModel.Tokens;
using RolePath.Application;
using RolePath.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddProblemDetails();

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        HttpLoggingFields.RequestMethod |
        HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode |
        HttpLoggingFields.Duration;

    options.CombineLogs = true;
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var keyPath = builder.Configuration["Jwt:PublicKeyPath"]
                      ?? throw new InvalidOperationException("JWT private key path is not configured.");

        var keyPem = File.ReadAllText(keyPath);

        using var rsa = RSA.Create();
        rsa.ImportFromPem(keyPem);

        var publicKey = new RsaSecurityKey(rsa.ExportParameters(false));

        var config = builder.Configuration;
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = config["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = config["Jwt:Audience"],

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
    });

builder.Services.AddAuthorization();

var keyPath = builder.Configuration["Jwt:PublicKeyPath"]
              ?? throw new InvalidOperationException("JWT private key path is not configured.");

var keyPem = File.ReadAllText(keyPath);

using var rsa = RSA.Create();
rsa.ImportFromPem(keyPem);

builder.Services.AddSingleton<SecurityKey>(_ => new RsaSecurityKey(rsa.ExportParameters(false)));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/swagger/index.html"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => TypedResults.Ok(new { Status = "Healthy" }));

app.MapGet("/api/v1/auth/me", (ClaimsPrincipal user) =>
{
    var userId = user.FindFirst("sub")?.Value;

    return userId is null ? Results.Unauthorized() : Results.Ok(new { UserId = userId });
}).RequireAuthorization();

app.Run();

public partial class Program { }