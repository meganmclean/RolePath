using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RolePath.Application.Companies;
using RolePath.Application.JobApplications;
using RolePath.Infrastructure.Persistence;
using RolePath.Infrastructure.Services;

namespace RolePath.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration,
        string contentRootPath)
    {
        var connectionString =
            ResolveConnectionString(
                configuration.GetConnectionString("DefaultConnection") ??
                throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
                contentRootPath);

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));

        return services;
    }

    private static string? ResolveConnectionString(string connectionString, string contentRootPath)
    {
        var stringBuilder = new SqliteConnectionStringBuilder(connectionString);

        if (stringBuilder.DataSource != ":memory:" && !Path.IsPathRooted(stringBuilder.DataSource))
        {
            stringBuilder.DataSource = Path.GetFullPath(Path.Combine(contentRootPath, stringBuilder.DataSource));
            Directory.CreateDirectory(Path.GetDirectoryName(stringBuilder.DataSource)!);
        }

        return stringBuilder.ToString();
    }

    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IJobApplicationService, JobApplicationService>();

        return services;
    }
}