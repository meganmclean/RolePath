using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RolePath.Api.Tests.Helpers;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Persistence;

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
    public async Task JobApplicationEndpoints_WhenUnauthenticated_ShouldReturnUnauthorized(string method, string url)
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.Unauthenticated);
        problem.TraceId().Should().NotBeNull();
    }

    [Fact]
    public async Task GetPaged_WithInvalidPageSize_ReturnsValidationProblem()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.GetAsync($"{ApplicationsBaseRoute}?PageSize=5");
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(options: TestJsonOptions.Default);

        result!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Errors.Keys.Should().Contain("PageSize");
    }

    [Fact]
    public async Task GetPaged_WhenPageSizeIsInvalid_Returns400()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var response = await client.GetAsync($"{ApplicationsBaseRoute}?pageSize=30");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails                                                                >(options: TestJsonOptions.Default);

        problem.Should().NotBeNull();
        problem.Errors.Keys.Should().Contain("PageSize");
        problem.Code().Should().Be(ApiErrorCodes.ValidationFailed);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }
    
    [Fact]
    public async Task GetById_WhenOwnedByAnotherUser_ReturnsNotFound()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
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

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(options: TestJsonOptions.Default);

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.JobApplicationNotFound);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }
    
    [Fact]
    public async Task GetById_ShouldSerialiseEnumsAsString()
    {
        var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        var application = TestDataFactory.CreateJobApplication(user.Id, company.Id);

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        using var response = await client.GetAsync($"{ApplicationsBaseRoute}/{application.Id}");
        
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        
        var root = json.RootElement;

        var status = root.GetProperty("status");
        status.ValueKind.Should().Be(JsonValueKind.String);
        status.GetString().Should().Be(application.ApplicationStatus.ToString());

        root.GetProperty("workArrangement").ValueKind.Should().Be(JsonValueKind.String);
        root.GetProperty("employmentType").ValueKind.Should().Be(JsonValueKind.String);
    }
    
    [Fact]
    public async Task Create_WithValidCommand_ReturnsCreated()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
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
        
        using var response = await client.PostAsJsonAsync("/api/v1/applications", command, options: TestJsonOptions.Default);
        
        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>(options: TestJsonOptions.Default);
        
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
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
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
        
        var response = await client.PostAsJsonAsync(ApplicationsBaseRoute, command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(options: TestJsonOptions.Default);

        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Errors.Should().ContainKey("JobUrl");
    }

    [Fact]
    public async Task Create_WithNumericEnum_ReturnsBadRequest()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var json = $$"""
            {
                "companyId": "{{company.Id}}",
                "jobTitle": "Software Developer",
                "workArrangement": 1,
                "employmentType": "FullTime"
            } 
            """;

        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(ApplicationsBaseRoute, content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        (await context.JobApplications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Create_WithMalformedJson_ReturnsBadRequest()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));

        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var json = """{ "jobTitle": """;
        
        using var content = new StringContent(json, Encoding.UTF8, "application/problem+json");
        
        using var response = await client.PostAsync(ApplicationsBaseRoute, content);
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(options: TestJsonOptions.Default);
        
        problem.Should().NotBeNull();
        ((JsonElement)problem.Extensions["code"]!).GetString().Should().Be(ApiErrorCodes.InvalidRequest);
        problem.Detail.Should().Be("The request could not be read.");
    }

    [Fact]
    public async Task Create_WithEmptyJobTitle_ReturnsBadRequest()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        var application = TestDataFactory.CreateJobApplication(user.Id, company.Id);
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });

        var command = CreateCommandFor(application) with { JobTitle = "" };
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        using var response =
            await client.PostAsJsonAsync(ApplicationsBaseRoute, command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(options: TestJsonOptions.Default);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        (await context.JobApplications.CountAsync()).Should().Be(0);
        
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("JobTitle");
        problem.Code().Should().Be(ApiErrorCodes.ValidationFailed);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }
    
    [Fact]
    public async Task Update_WithStaleVersion_ReturnsConflict()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        var application = TestDataFactory.CreateJobApplication(user.Id, company.Id);

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });

        var command = UpdateCommandFor(application) with { Version = Guid.NewGuid() };

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        using var response = await client.PutAsJsonAsync($"{ApplicationsBaseRoute}/{application.Id}", command, options: TestJsonOptions.Default);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(options: TestJsonOptions.Default);
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status409Conflict);

        var errorCode = (JsonElement)problem.Extensions["code"]!;
        errorCode.GetString().Should().Be(ApiErrorCodes.ConcurrencyConflict);
    }
    
    [Fact]
    public async Task Update_WhenClearingAppliedOnOnSubmittedApplication_ReturnsBadRequest()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();
        
        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        var created = DateTime.UtcNow.AddDays(-5);
        var appliedOn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));
        
        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            ApplicationStatus = ApplicationStatus.Applied,
            AppliedOn = appliedOn,
            IsArchived = false,
            CreatedAtUtc = created,
            UpdatedAtUtc = appliedOn.ToDateTime(TimeOnly.MinValue),
            Version = Guid.NewGuid()
        };

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var command = UpdateCommandFor(application) with { AppliedOn = null, Version = application.Version };
        
        var response = await client.PutAsJsonAsync($"{ApplicationsBaseRoute}/{application.Id}", command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestJsonOptions.Default);
        
        problem.Should().NotBeNull();
        ((JsonElement)problem.Extensions["code"]!).GetString().Should().Be(ApiErrorCodes.AppliedOnRequired);
        problem.Errors.Should().ContainKey(nameof(UpdateJobApplicationCommand.AppliedOn));
    }
    
    [Fact]
    public async Task Archive_WhenApplicationIsActive_ReturnsOk()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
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

        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>(options: TestJsonOptions.Default);

        result.Should().NotBeNull();
        result.Id.Should().Be(application.Id);
        result.IsArchived.Should().BeTrue();
        result.UpdatedAtUtc.Should().BeAfter(now);
        result.Version.Should().NotBe(originalVersion);
    }
    
    [Fact]
    public async Task Update_WithStaleVersion_ReturnsCuratedDetail()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");
        var application = TestDataFactory.CreateJobApplication(user.Id, company.Id);

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
            context.JobApplications.Add(application);
        });

        var command = UpdateCommandFor(application) with { Version = Guid.NewGuid() };

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        using var response = await client.PutAsJsonAsync($"{ApplicationsBaseRoute}/{application.Id}", command, options: TestJsonOptions.Default);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(options: TestJsonOptions.Default);
        
        problem.Should().NotBeNull();
        problem.Detail.Should().NotBeNullOrWhiteSpace();
        problem.Detail.Should().NotContain("Exception of type");
        problem.Detail.Should().NotContain("Rolepath.");
    }
    
    
    
    private static UpdateJobApplicationCommand UpdateCommandFor(JobApplication application)
    {
        var command = new UpdateJobApplicationCommand(
            CompanyId: application.CompanyId,
            JobTitle: application.JobTitle,
            JobUrl: application.JobUrl,
            Location: application.Location,
            WorkArrangement: application.WorkArrangement,
            EmploymentType: application.EmploymentType,
            AppliedOn: application.AppliedOn,
            SalaryMin: application.SalaryMin,
            SalaryMax: application.SalaryMax,
            SalaryCurrency: application.SalaryCurrency,
            SalaryPeriod: application.SalaryPeriod,
            Notes: application.Notes,
            Version: application.Version
        );
        return command;
    }
    
    private static CreateJobApplicationCommand CreateCommandFor(JobApplication application)
    {
        var command = new CreateJobApplicationCommand(
            CompanyId: application.CompanyId,
            JobTitle: application.JobTitle,
            JobUrl: application.JobUrl,
            Location: application.Location,
            WorkArrangement: application.WorkArrangement,
            EmploymentType: application.EmploymentType,
            AppliedOn: application.AppliedOn,
            SalaryMin: application.SalaryMin,
            SalaryMax: application.SalaryMax,
            SalaryCurrency: application.SalaryCurrency,
            SalaryPeriod: application.SalaryPeriod,
            Notes: application.Notes
        );
        return command;
    }
}