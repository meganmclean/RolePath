using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using RolePath.Domain.Configuration;
using RolePath.Infrastructure;
using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;
using RolePath.Web;
using RolePath.Web.Authentication;
using RolePath.Web.Components;
using RolePath.Web.Components.Account;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.Configure<Jwt>(builder.Configuration.GetSection(Jwt.SectionName));
var jwt = builder.Configuration.GetSection(Jwt.SectionName).Get<Jwt>();

builder.Services.AddSingleton<RSA>(_ =>
{
    var privateKeyPath = jwt?.PrivateKeyPath
                         ?? throw new InvalidOperationException("JWT private key path is not configured.");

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

builder.Services.AddSingleton(sp =>
{
    var rsa = sp.GetRequiredService<RSA>();

    return new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);
});

builder.Services.AddSingleton<IDelegatedTokenService, DelegatedTokenService>();

builder.Services.AddHttpClient<RolePathApiClient>(client =>
{
    var baseUrl = builder.Configuration["RolePathApi:BaseUrl"]
        ?? throw new InvalidOperationException("RolePath API base URL is not configured.");

    client.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
