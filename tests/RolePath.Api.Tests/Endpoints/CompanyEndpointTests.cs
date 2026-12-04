using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Api.Tests.Helpers;
using RolePath.Application.Common;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;

namespace RolePath.Api.Tests.Endpoints;

public class CompanyEndpointTests
{
    private const string CompaniesRoute = "/api/v1/companies";

    [Fact]
    public async Task GetAll_WhenAuthenticated_ShouldReturnOnlyOwnedCompanies()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var otherUser = TestDataFactory.CreateTestUser("other@example.com");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.AddRange(user, otherUser);

            context.Companies.AddRange(
                TestDataFactory.CreateCompany(user.Id, "Nike"),
                TestDataFactory.CreateCompany(otherUser.Id, "Lego"));
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.GetAsync(CompaniesRoute);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var companies = await response.Content
            .ReadFromJsonAsync<List<CompanyResponse>>();

        companies.Should().ContainSingle()
            .Which.Name.Should().Be("Nike");
    }

    [Fact]
    public async Task GetById_WhenCompanyExistsAndBelongsToUser_ShouldReturnCompany()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var company = TestDataFactory.CreateCompany(user.Id, "Nike");
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(company);
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var response = await client.GetAsync($"{CompaniesRoute}/{company.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<CompanyResponse>();
        
        result.Should().NotBeNull();
        result.Id.Should().Be(company.Id);
        result.Name.Should().Be(company.Name);
    }

    [Fact]
    public async Task GetAll_WithSearchLongerThan150Characters_ReturnsBadRequest()
    {
        using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));
        
        using var client =  AuthenticatedTestClient.Create(factory, user.Id);

        var search = new string('a', 151);
        
        var response = await client.GetAsync($"{CompaniesRoute}?search={search}");
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.ValidationFailed);
        problem.Errors.Keys.Should().Contain(nameof(CompanyQuery.Search));
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetById_WhenCompanyDoesNotExistOrBelongsToAnotherUser_ShouldReturnNotFound(bool belongsToAnotherUser)
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var otherUser = TestDataFactory.CreateTestUser("other@example.com");
        
        var company = TestDataFactory.CreateCompany(otherUser.Id, "Nike");
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.AddRange(user, otherUser);
            
            if (belongsToAnotherUser)
                context.Companies.Add(company);
        });
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.GetAsync($"{CompaniesRoute}/{company.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(options: TestJsonOptions.Default);
        
        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.CompanyNotFound);
        problem.TraceId().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Create_WhenValidCommand_ShouldReturnCreatedCompany()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));

        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var command = new CreateCompanyCommand("Lego", "https://lego.com", "Sydney", "Potential employer");
       
        var response = await client.PostAsJsonAsync(CompaniesRoute, command);
        
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var company = await response.Content.ReadFromJsonAsync<CompanyResponse>();

        company.Should().NotBeNull();
        company.Id.Should().NotBeEmpty();
        company.Name.Should().Be(command.Name);
        company.WebsiteUrl.Should().Be(command.WebsiteUrl);
        company.Location.Should().Be(command.Location);
        company.Notes.Should().Be(command.Notes);
        
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location.AbsolutePath.Should().Be($"{CompaniesRoute}/{company.Id}");
    }

    [Fact]
    public async Task Create_WhenInvalidCommand_ShouldReturnBadRequest()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();

        await DatabaseSeeder.SeedAsync(factory, context => context.Users.Add(user));

        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var command = new CreateCompanyCommand(null!, "https://lego.com", "Sydney", "Potential employer");
        
        var response = await client.PostAsJsonAsync(CompaniesRoute, command);
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task Create_WhenDuplicateCompanyName_ShouldReturnConflict()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.Add(TestDataFactory.CreateCompany(user.Id, "Lego"));
        });

        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var command = new CreateCompanyCommand("LEGO", null, null, null);
        
        var response = await client.PostAsJsonAsync(CompaniesRoute, command);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Extensions["code"]?.ToString()
            .Should().Be("company_name_duplicate");
    }

    [Fact]
    public async Task Update_WhenValidCommand_ShouldReturnUpdatedCompany()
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
        
        var command = new UpdateCompanyCommand("Nike", "https://nike.com", "Sydney", "Potential employer");

        var response = await client.PutAsJsonAsync($"{CompaniesRoute}/{company.Id}", command);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var updatedCompany = await response.Content.ReadFromJsonAsync<CompanyResponse>();
        
        updatedCompany.Should().NotBeNull();
        updatedCompany.Id.Should().Be(company.Id);
        updatedCompany.Name.Should().Be(command.Name);
        updatedCompany.WebsiteUrl.Should().Be(command.WebsiteUrl);
        updatedCompany.Location.Should().Be(command.Location);
        updatedCompany.Notes.Should().Be(command.Notes);
    }

    [Fact]
    public async Task Update_WhenInvalidCommand_ShouldReturnBadRequest()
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
        
        var command = new UpdateCompanyCommand(null!, "https://nike.com", "Sydney", "Potential employer");

        var response = await client.PutAsJsonAsync($"{CompaniesRoute}/{company.Id}", command);
        
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task Update_WhenCompanyBelongsToAnotherUser_ShouldReturnNotFound()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var otherUser = TestDataFactory.CreateTestUser("other@example.com");
        
        var company = TestDataFactory.CreateCompany(user.Id, "Lego");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.AddRange(user, otherUser);
            context.Companies.Add(company);
        });

        using var client = AuthenticatedTestClient.Create(factory, otherUser.Id);
        
        var command = new UpdateCompanyCommand("Nike", "https://nike.com", "Sydney", "Potential employer");

        var response = await client.PutAsJsonAsync($"{CompaniesRoute}/{company.Id}", command);
        
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WhenCompanyNameExists_ShouldReturnConflict()
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var existingCompany = TestDataFactory.CreateCompany(user.Id, "Lego");
        var companyToUpdate = TestDataFactory.CreateCompany(user.Id, "Nike");

        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.Add(user);
            context.Companies.AddRange(existingCompany, companyToUpdate);
        });
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var command = new UpdateCompanyCommand("LEGO", "https://lego.com", "Sydney", "Potential employer");
        
        var response = await client.PutAsJsonAsync($"{CompaniesRoute}/{companyToUpdate.Id}", command);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Delete_WhenCompanyExists_ShouldReturnNoContent()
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

        var response = await client.DeleteAsync($"{CompaniesRoute}/{company.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_WhenCompanyDoesNotExistOrBelongsToAnotherUser_ShouldReturnNotFound(bool belongsToAnotherUser)
    {
        await using var factory = new RolePathApiFactory();
        await factory.InitialiseDatabaseAsync();

        var user = TestDataFactory.CreateTestUser();
        var otherUser = TestDataFactory.CreateTestUser("other@example.com");
        
        var company = TestDataFactory.CreateCompany(otherUser.Id, "Lego");
        
        await DatabaseSeeder.SeedAsync(factory, context =>
        {
            context.Users.AddRange(user, otherUser);
            
            if (belongsToAnotherUser)
                context.Companies.Add(company);
        });
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);

        var response = await client.DeleteAsync($"{CompaniesRoute}/{company.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_WhenCompanyHasApplications_ShouldReturnConflict()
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
        
        using var client = AuthenticatedTestClient.Create(factory, user.Id);
        
        var response = await client.DeleteAsync($"{CompaniesRoute}/{company.Id}");
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        
        problem.Should().NotBeNull();
        problem.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Code().Should().Be(ApiErrorCodes.CompanyHasApplications);
    }
    
    [Theory]
    [InlineData("GET", "/api/v1/companies")]
    [InlineData("GET", "/api/v1/companies/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/v1/companies")]
    [InlineData("PUT", "/api/v1/companies/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/v1/companies/00000000-0000-0000-0000-000000000001")]
    public async Task CompanyEndpoints_WhenUnauthenticated_ShouldReturnUnauthorized(string method, string url)
    {
        await using var factory = new RolePathApiFactory();
        
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.Unauthenticated);
        problem.TraceId().Should().NotBeNull();
    }
}