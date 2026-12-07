using System.Net;
using FluentAssertions;
using RolePath.Application.Common;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Responses;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.UnitTests.Infrastructure;
using RolePath.Web.ApiClients;

namespace RolePath.UnitTests.Web.ApiClients.Companies;

public class CompanyApiClientTests
{
    private static readonly DateTime TestTimestamp = new (2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    
    [Fact]
    public async Task GetAllAsync_WhenCompaniesExist_ReturnsCompanies()
    {
        var expected = new[]
        {
            new CompanyResponse(
                Guid.NewGuid(),
                "Lego",
                "https://lego.com",
                "Perth",
                null,
                TestTimestamp,
                TestTimestamp)
        };

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be(TestRoutes.Companies);

            return Task.FromResult(HttpResponses.Json(expected));
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);

        var result = await apiClient.GetAllAsync(null);

        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task GetAllAsync_WhenNoCompaniesExist_ReturnsEmptyList()
    {
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be(TestRoutes.Companies);

            return Task.FromResult(HttpResponses.Json(Array.Empty<CompanyResponse>()));
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);

        var result = await apiClient.GetAllAsync(null);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_WhenApiReturnsServerError_ThrowsApiException()
    {
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(HttpResponses.Problem(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError)));

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);

        Func<Task> act = () => apiClient.GetAllAsync(null);
        
        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }
    
    [Fact]
    public async Task GetByIdAsync_WhenCompanyExists_ReturnsCompany()
    {
        var companyId = Guid.NewGuid();
        var expected = new CompanyResponse(

            Id: companyId,
            Name: "Lego",
            WebsiteUrl: "https://lego.com",
            Location: "Perth",
            Notes: null,
            CreatedAtUtc: TestTimestamp,
            UpdatedAtUtc: TestTimestamp
        );
        
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.Companies}/{companyId}");

            return Task.FromResult(HttpResponses.Json(expected));
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);

        var result = await apiClient.GetByIdAsync(companyId);

        result.Should().BeEquivalentTo(expected);
    }
    
    [Fact]
    public async Task GetByIdAsync_WhenCompanyDoesNotExist_ThrowsNotFoundCode()
    {
        var companyId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.Companies}/{companyId}");

            return Task.FromResult(HttpResponses.Problem(HttpStatusCode.NotFound, ApiErrorCodes.CompanyNotFound));
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);
        
        Func<Task> act = () => apiClient.GetByIdAsync(companyId);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
        exception.Which.Code.Should().Be(ApiErrorCodes.CompanyNotFound);
    }

    [Fact]
    public async Task CreateAsync_WhenSuccessful_ReturnsTheCreatedCompany()
    {
        var command = new CreateCompanyCommand(
            Name: "Lego",
            WebsiteUrl: "https://lego.com",
            Location: "Perth",
            Notes: null
        );

        var expected = new CompanyResponse(
            Id: Guid.NewGuid(),
            Name: command.Name,
            WebsiteUrl: command.WebsiteUrl,
            Location: command.Location,
            Notes: command.Notes,
            CreatedAtUtc: TestTimestamp,
            UpdatedAtUtc: TestTimestamp
        );

        var handler = new FakeHttpMessageHandler(async (request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Post);
            request.RequestUri!.AbsolutePath.Should().Be(TestRoutes.Companies);

            var body = await request.Content!.ReadFromJsonAsync<CreateCompanyCommand>();

            body.Should().BeEquivalentTo(command);

            return HttpResponses.Json(expected, HttpStatusCode.Created);
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);
        
        var result = await apiClient.CreateAsync(command);
        
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task UpdateAsync_WhenCompanyExists_ReturnsTheUpdatedCompany()
    {
        var companyId = Guid.NewGuid();
        var command = new UpdateCompanyCommand(
            Name: "Lego",
            WebsiteUrl: "https://lego.com",
            Location: "Perth",
            Notes: null
        );

        var expected = new CompanyResponse(
            Id: companyId,
            Name: command.Name,
            WebsiteUrl: command.WebsiteUrl,
            Location: command.Location,
            Notes: command.Notes,
            CreatedAtUtc: TestTimestamp,
            UpdatedAtUtc: TestTimestamp
        );

        var handler = new FakeHttpMessageHandler( async (request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Put);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.Companies}/{companyId}");

            var body = await request.Content!.ReadFromJsonAsync<UpdateCompanyCommand>();
            
            body.Should().BeEquivalentTo(command);

            return HttpResponses.Json(expected);
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);
        
        var result = await apiClient.UpdateAsync(companyId, command);
        
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task DeleteAsync_WhenSuccessful_CompletesWithoutError()
    {
        var companyId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Delete);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.Companies}/{companyId}");

            return Task.FromResult(HttpResponses.Empty());
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);

        await apiClient.DeleteAsync(companyId);
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyHasApplications_ThrowsApiException()
    {
        var companyId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Delete);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.Companies}/{companyId}");

            return Task.FromResult(HttpResponses.Problem(HttpStatusCode.Conflict,
                ApiErrorCodes.CompanyHasApplications));
        });

        var apiClient = ApiClientTestFactory.CreateCompanyClient(handler);
        
        Func<Task> act = () => apiClient.DeleteAsync(companyId);
        
        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}