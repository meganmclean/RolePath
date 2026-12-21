using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RolePath.Api;
using RolePath.Api.Endpoints;
using RolePath.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi(builder.Configuration, builder.Environment);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.MigrateAsync();

    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseHttpLogging();

app.UseAuthentication();
app.UseAuthorization();

app.MapCompanyEndpoints();
app.MapJobApplicationEndpoints();
app.MapInterviewEndpoints();
app.MapFollowUpEndpoints();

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