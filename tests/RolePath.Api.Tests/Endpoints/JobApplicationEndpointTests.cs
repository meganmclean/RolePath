using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Application.Common;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Api.Tests.Endpoints;

public class JobApplicationEndpointTests
{
    [Theory]
    [InlineData("GET", "/api/v1/applications")]
    [InlineData("GET", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/v1/applications")]
    [InlineData("PUT", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/v1/applications/00000000-0000-0000-0000-000000000001")]
    public async Task JobApplicationEndpoints_WhenUnauthenticated_ShouldReturnUnauthorized(string method, string url)
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.Unauthenticated);
        problem.TraceId().Should().NotBeNull();
    }

    [Fact]
    public async Task GetPaged_WhenPageSizeIsInvalid_Returns400()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await factory.SeedAsync(user, company);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var response = await client.GetAsync($"{TestRoutes.JobApplications}?pageSize=30");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadValidationProblemAsync();

        problem.Should().NotBeNull();
        problem.Errors.Keys.Should().Contain("PageSize");
        problem.Code().Should().Be(ApiErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task GetById_WhenOwnedByAnotherUser_ReturnsNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");

        var company = TestCompany.Create(otherUser.Id);

        var application = TestJobApplication.Create(otherUser.Id, company.Id);

        await factory.SeedAsync(user, otherUser, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var response = await client.GetAsync($"{TestRoutes.JobApplications}/{application.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.JobApplicationNotFound);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetById_ShouldSerialiseEnumsAsString()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync($"{TestRoutes.JobApplications}/{application.Id}");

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
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await factory.SeedAsync(user, company);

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

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response =
            await client.PostAsJsonAsync("/api/v1/applications", command, options: TestJsonOptions.Default);

        var result = await response.ReadJsonAsync<JobApplicationResponse>();

        result!.CompanyId.Should().Be(company.Id);
        result.JobTitle.Should().Be(command.JobTitle);
        result.JobUrl.Should().Be(command.JobUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location.AbsolutePath.Should().Be($"{TestRoutes.JobApplications}/{result.Id}");
    }

    [Fact]
    public async Task Create_WithInvalidCommand_ReturnsValidationProblem()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await factory.SeedAsync(user, company);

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

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var response =
            await client.PostAsJsonAsync(TestRoutes.JobApplications, command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadValidationProblemAsync();

        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Errors.Should().ContainKey("JobUrl");
    }

    [Fact]
    public async Task Create_WithNumericEnum_ReturnsBadRequest()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await factory.SeedAsync(user, company);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var json = $$"""
                     {
                         "companyId": "{{company.Id}}",
                         "jobTitle": "Software Developer",
                         "workArrangement": 1,
                         "employmentType": "FullTime"
                     } 
                     """;

        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(TestRoutes.JobApplications, content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var count = await factory.QueryAsync(ctx => ctx.JobApplications.CountAsync());
        count.Should().Be(0);
    }

    [Fact]
    public async Task Create_WithMalformedJson_ReturnsBadRequest()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();

        await factory.SeedAsync(user);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var json = """{ "jobTitle": """;

        using var content = new StringContent(json, Encoding.UTF8, "application/problem+json");

        using var response = await client.PostAsync(TestRoutes.JobApplications, content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        ((JsonElement)problem.Extensions["code"]!).GetString().Should().Be(ApiErrorCodes.InvalidRequest);
        problem.Detail.Should().Be("The request could not be read.");
    }

    [Fact]
    public async Task Create_WithEmptyJobTitle_ReturnsBadRequest()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await factory.SeedAsync(user, company);

        var command = JobApplicationCommands.ValidCreate(company.Id) with { JobTitle = "" };

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response =
            await client.PostAsJsonAsync(TestRoutes.JobApplications, command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadValidationProblemAsync();

        var count = await factory.QueryAsync(ctx => ctx.JobApplications.CountAsync());

        count.Should().Be(0);

        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("JobTitle");
        problem.Code().Should().Be(ApiErrorCodes.ValidationFailed);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Create_WithAnotherUsersCompany_ReturnsNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var otherUsersCompany = TestCompany.Create(otherUser.Id);

        await factory.SeedAsync(user, otherUser, otherUsersCompany);

        var command = JobApplicationCommands.ValidCreate(otherUsersCompany.Id);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response =
            await client.PostAsJsonAsync(TestRoutes.JobApplications, command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var probem = await response.ReadProblemAsync();

        probem.Should().NotBeNull();
        probem.Code().Should().Be(ApiErrorCodes.CompanyNotFound);
    }

    [Fact]
    public async Task Update_WithValidCommand_ReturnsOk()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, "Software Developer");

        await factory.SeedAsync(user, company, application);

        var command = JobApplicationCommands.UpdateFor(application) with { JobTitle = "Platform Engineer" };

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updatedApplication = await response.ReadJsonAsync<JobApplicationResponse>();

        updatedApplication.Should().NotBeNull();
        updatedApplication.JobTitle.Should().Be("Platform Engineer");
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsConflict()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        var command = JobApplicationCommands.UpdateFor(application) with { Version = Guid.NewGuid() };

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status409Conflict);

        var errorCode = (JsonElement)problem.Extensions["code"]!;
        errorCode.GetString().Should().Be(ApiErrorCodes.ConcurrencyConflict);
    }

    [Fact]
    public async Task Update_WhenClearingAppliedOnOnSubmittedApplication_ReturnsBadRequest()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        var created = DateTime.UtcNow.AddDays(-5);
        var appliedOn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));

        var application =
            TestJobApplication.Create(user.Id, company.Id, appliedOn: appliedOn, status: ApplicationStatus.Applied);
        application.CreatedAtUtc = created;

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var command = JobApplicationCommands.UpdateFor(application) with { AppliedOn = null };

        var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadValidationProblemAsync();

        problem.Should().NotBeNull();
        ((JsonElement)problem.Extensions["code"]!).GetString().Should().Be(ApiErrorCodes.AppliedOnRequired);
        problem.Errors.Should().ContainKey(nameof(UpdateJobApplicationCommand.AppliedOn));
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsCuratedDetail()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        var command = JobApplicationCommands.UpdateFor(application) with { Version = Guid.NewGuid() };

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Detail.Should().NotBeNullOrWhiteSpace();
        problem.Detail.Should().NotContain("Exception of type");
        problem.Detail.Should().NotContain("RolePath.");
    }

    [Fact]
    public async Task Update_WithAnotherUsersCompany_ReturnsNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var usersCompany = TestCompany.Create(user.Id);
        var otherUsersCompany = TestCompany.Create(otherUser.Id);
        var application = TestJobApplication.Create(user.Id, usersCompany.Id);

        await factory.SeedAsync(user, otherUser, usersCompany, otherUsersCompany, application);

        var command = JobApplicationCommands.ValidUpdate() with
        {
            CompanyId = otherUsersCompany.Id, Version = application.Version
        };

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.CompanyNotFound);
    }

    [Fact]
    public async Task Update_WithStatusOrUserIdInBody_IgnoresThem()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var body = JsonSerializer.SerializeToNode(JobApplicationCommands.UpdateFor(application),
            TestJsonOptions.Default)!.AsObject();
        body["userId"] = otherUser.Id;
        body["applicationStatus"] = "Withdrawn";

        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        using var response = await client.PutAsync($"{TestRoutes.JobApplications}/{application.Id}", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var appResponse = await response.ReadJsonAsync<JobApplicationResponse>();

        appResponse.Should().NotBeNull();
        appResponse.Status.Should().Be(ApplicationStatus.Interested);

        var persisted = await factory
            .QueryAsync(ctx => ctx.JobApplications
                .AsNoTracking()
                .SingleAsync(a => a.Id == application.Id));

        persisted.Should().NotBeNull();
        persisted.UserId.Should().Be(user.Id);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);
    }

    [Fact]
    public async Task Update_WithInvalidCommand_ReturnsBadRequestAndLeavesRowUnchanged()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var command = JobApplicationCommands.ValidUpdate() with { JobTitle = new string('a', 151) };

        using var response = await client.PutAsJsonAsync($"{TestRoutes.JobApplications}/{application.Id}", command,
            TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var persisted = await factory
            .QueryAsync(ctx => ctx.JobApplications
                .AsNoTracking()
                .SingleAsync(a => a.Id == application.Id));

        persisted.Should().NotBeNull();
        persisted.JobTitle.Should().Be(application.JobTitle);
    }

    [Fact]
    public async Task Delete_WhenOwned_ReturnsNoContent()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.DeleteAsync($"{TestRoutes.JobApplications}/{application.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_WhenOwnedByAnotherUser_ReturnsNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(user.Id);
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, company.Id);

        await factory.SeedAsync(user, otherUser, company, otherUsersApplication);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.DeleteAsync($"{TestRoutes.JobApplications}/{otherUsersApplication.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Restore_WhenArchived_ReturnsOk()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();
        
        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        application.IsArchived = true;

        var initialArchiveState = application.IsArchived;
        await factory.SeedAsync(user, company, application);
        
        using var client = factory.CreateAuthenticatedClient(user.Id);
        
        using var response = await client.PostAsync($"{TestRoutes.JobApplications}/{application.Id}/restore", null);
        
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var updatedApplication = await response.ReadJsonAsync<JobApplicationResponse>();
        
        initialArchiveState.Should().BeTrue();
        
        updatedApplication.Should().NotBeNull();
        updatedApplication.IsArchived.Should().BeFalse();
    }

    [Fact]
    public async Task GetPaged_ReturnsOnlyOwnedApplicationsPaged()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(user.Id);
        var otherCompany = TestCompany.Create(otherUser.Id, "Nike");

        var start = DateTime.UtcNow.AddDays(-1);

        var owned = Enumerable.Range(1, 22)
            .Select(i =>
            {
                var application = TestJobApplication.Create(user.Id, company.Id, $"Developer {i:D2}");
                application.UpdatedAtUtc = start.AddMinutes(i);
                return application;
            })
            .ToList();

        var notOwned = TestJobApplication.Create(otherUser.Id, otherCompany.Id, "Other user's application");

        await factory.SeedAsync([user, otherUser, company, otherCompany, .. owned, notOwned]);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var firstResponse = await client.GetAsync($"{TestRoutes.JobApplications}?pageNumber=1&pageSize=20");
        using var secondResponse = await client.GetAsync($"{TestRoutes.JobApplications}?pageNumber=2&pageSize=20");

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var firstPage = await firstResponse.ReadJsonAsync<PagedResult<JobApplicationResponse>>();
        var secondPage = await secondResponse.ReadJsonAsync<PagedResult<JobApplicationResponse>>();

        firstPage!.TotalCount.Should().Be(22);
        firstPage.PageNumber.Should().Be(1);
        firstPage.Items.Should().HaveCount(20);

        secondPage!.TotalCount.Should().Be(22);
        secondPage.PageNumber.Should().Be(2);
        secondPage.Items.Should().HaveCount(2);

        firstPage.Items.Concat(secondPage.Items)
            .Select(a => a.Id)
            .Should().BeEquivalentTo(owned.Select(a => a.Id));
    }

    [Fact]
    public async Task Archive_WhenApplicationIsActive_ReturnsOk()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        var now = DateTime.UtcNow;
        var application = TestJobApplication.Create(user.Id, company.Id, "Software Developer", isArchived: false);

        var originalVersion = application.Version;

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var response = await client.PostAsync($"{TestRoutes.JobApplications}/{application.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadJsonAsync<JobApplicationResponse>();

        result.Should().NotBeNull();
        result.Id.Should().Be(application.Id);
        result.IsArchived.Should().BeTrue();
        result.UpdatedAtUtc.Should().BeAfter(now);
        result.Version.Should().NotBe(originalVersion);
    }
}