using System.Security.Claims;
using FluentValidation;
using RolePath.Api;
using RolePath.Api.Endpoints;
using RolePath.Application.JobApplications.Commands;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddApi(builder.Configuration);

foreach (var r in AssemblyScanner.FindValidatorsInAssembly(
             typeof(CreateJobApplicationCommand).Assembly, includeInternalTypes: true))
    Console.WriteLine($"{r.InterfaceType} -> {r.ValidatorType}");

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/swagger/index.html"));
}

app.UseHttpsRedirection();
app.UseHttpLogging();

app.UseAuthentication();
app.UseAuthorization();

app.MapCompanyEndpoints();
app.MapJobApplicationEndpoints();

app.MapGet("/health", () => TypedResults.Ok(new { Status = "Healthy" }));

app.MapGet("/api/v1/auth/me", (ClaimsPrincipal user) =>
{
    var userId = user.FindFirst("sub")?.Value;

    return userId is null ? Results.Unauthorized() : Results.Ok(new { UserId = userId });
}).RequireAuthorization();

app.Run();

public partial class Program
{
}