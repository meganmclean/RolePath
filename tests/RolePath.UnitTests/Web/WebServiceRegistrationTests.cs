using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using RolePath.Application.Companies;
using RolePath.Application.JobApplications;
using RolePath.Web;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Configuration;

namespace RolePath.UnitTests.Web;

public class WebServiceRegistrationTests
{
    private static IServiceCollection RegisterWebServices()
    {
        // Only what AddWeb reads while registering. Nothing here is ever
        // connected to: no service that uses these values gets resolved.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Data Source=:memory:",
                ["RolePathApi:BaseUrl"] = "https://localhost:5001",
                [$"{JwtOptions.SectionName}:Issuer"] = "test-issuer",
                [$"{JwtOptions.SectionName}:Audience"] = "test-audience",
                [$"{JwtOptions.SectionName}:PrivateKeyPath"] = "unused.pem",
                [$"{JwtOptions.SectionName}:LifetimeMinutes"] = "5"
            })
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.ContentRootPath.Returns(AppContext.BaseDirectory);
        
        var services = new ServiceCollection();
        services.AddWeb(configuration, environment);

        return services;
    }

    [Theory]
    [InlineData(typeof(ICompanyService))]
    [InlineData(typeof(IJobApplicationService))]
    public void AddWeb_ShouldNotRegisterBusinessServices(Type businessService)
    {
        using var provider = RegisterWebServices().BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService(businessService).Should()
            .BeNull("Blazor must reach business data only through the API (spec §3.4)");
    }

    [Fact]
    public void AddWeb_ShouldRegisterTypedApiClients()
    {
        var services = RegisterWebServices();

        services.Should().Contain(d => d.ServiceType == typeof(ICompanyApiClient),
            "Web talks to the API through typed clients");
    }
}