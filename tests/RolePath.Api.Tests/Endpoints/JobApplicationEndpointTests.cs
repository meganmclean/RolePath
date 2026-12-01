using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Api.Tests.Helpers;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;

namespace RolePath.Api.Tests.Endpoints;

public class JobApplicationEndpointTests
{
    private const string ApplicationsBaseRoute = "/api/v1/applications";
    
    [Theory]
    [InlineData("GET", "/api/v1/applications")]
    [InlineData("GET", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/v1/applications")]
    [InlineData("PUT", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    public async Task CompanyEndpoints_WhenUnauthenticated_ShouldReturnUnauthorized(string method, string url)
    {
        using var factory = new RolePathApiFactory();
        
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetPaged_WithInvalidPageSize_ReturnsValidationProblem()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser("user@example.com");

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.GetAsync($"{ApplicationsBaseRoute}?PageSize=5");
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();

        result!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Errors.Keys.Should().Contain("PageSize");
    }
    
    [Fact]
    public async Task GetById_WhenOwnedByAnotherUser_ReturnsNotFound()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser("user@example.com");
        var otherUser = TestDataFactory.CreateTestUser("other@example.com");

        var company = TestDataFactory.CreateCompany(otherUser.Id, "Lego");

        var application = TestDataFactory.CreateJobApplication(otherUser.Id, company.Id);
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.AddRange(user, otherUser);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.GetAsync($"{ApplicationsBaseRoute}/{application.Id}");
        
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
    
    [Fact]
    public async Task Create_WithValidCommand_ReturnsCreated()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser("user@example.com");
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });
        
        var command = new CreateJobApplicationCommand(
            CompanyId: company.Id,
            JobTitle: "Software Developer",
            JobUrl: "https://lego.com",
            Location: null, 
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null
        );

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        using var response = await client.PostAsJsonAsync("/api/v1/applications", command);
        
        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>();
        
        result!.CompanyId.Should().Be(company.Id);
        result.JobTitle.Should().Be(command.JobTitle);
        result.JobUrl.Should().Be(command.JobUrl);
        
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location.AbsolutePath.Should().Be($"{ApplicationsBaseRoute}/{result.Id}");
    }
    
    [Fact]
    public async Task Create_WithInvalidCommand_ReturnsValidationProblem()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser("user@example.com");
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });
        
        var command = new CreateJobApplicationCommand(
            CompanyId: company.Id,
            JobTitle: "Software Developer",
            JobUrl: "lego.com",
            Location: null, 
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null
        );

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var response = await client.PostAsJsonAsync(ApplicationsBaseRoute, command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();

        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Errors.Should().ContainKey("JobUrl");
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsConflict()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser("user@example.com");
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        var application = TestDataFactory.CreateJobApplication(user.Id, company.Id);

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });
        
        var command = new UpdateJobApplicationCommand(
            CompanyId: company.Id,
            JobTitle: "Software Developer",
            JobUrl: "https://lego.com",
            Location: null,
            WorkArrangement: WorkArrangement.Unspecified,
            EmploymentType: EmploymentType.Unspecified,
            AppliedOn: null,
            SalaryMin: null,
            SalaryMax: null,
            SalaryCurrency: null,
            SalaryPeriod: null,
            Notes: null,
            Version: Guid.NewGuid()
        );

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        using var response = await client.PutAsJsonAsync($"{ApplicationsBaseRoute}/{application.Id}", command);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status409Conflict);

        var errorCode = (JsonElement)problem.Extensions["code"];
        errorCode.GetString().Should().Be("concurrency_conflict");
    }

    [Fact]
    public async Task Archive_WhenApplicationIsActive_ReturnsOk()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        var user = TestDataFactory.CreateTestUser("user@example.com");
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        
        var now = DateTime.UtcNow;
        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            IsArchived = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };
        
        var originalVersion = application.Version;
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var response = await client.PostAsync($"{ApplicationsBaseRoute}/{application.Id}/archive", null);
        
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>();
        
        result.Should().NotBeNull();
        result.Id.Should().Be(application.Id);
        result.IsArchived.Should().BeTrue();
        result.UpdatedAtUtc.Should().BeAfter(now);
        result.Version.Should().NotBe(originalVersion);
    }
}