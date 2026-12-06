using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Application.Common;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;

namespace RolePath.UnitTests.Web.ApiClients.Companies;

public class CompanyApiClientTests
{
    private const string CompanyBaseRoute = "/api/v1/companies";
    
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
            request.RequestUri!.AbsolutePath.Should().Be(CompanyBaseRoute);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(expected)
            });
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());

        var result = await apiClient.GetAllAsync(null);

        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task GetAllAsync_WhenNoCompaniesExist_ReturnsEmptyList()
    {
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be(CompanyBaseRoute);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(Array.Empty<CompanyResponse>())
            });
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());

        var result = await apiClient.GetAllAsync(null);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_WhenApiReturnsServerError_ThrowsApiException()
    {
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(
            HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error"
            })
        }));

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());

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
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(expected)
            });
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());

        var result = await apiClient.GetByIdAsync(companyId);

        result.Should().BeEquivalentTo(expected);
    }
    
    [Fact]
    public async Task GetByIdAsync_WhenCompanyDoesNotExist_ThrowsNotFoundCode()
    {
        var companyId = Guid.NewGuid();

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Resource not found"
        };
        problem.Extensions["code"] = ApiErrorCodes.CompanyNotFound;
        
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = JsonContent.Create(problem, mediaType: new MediaTypeHeaderValue("application/problem+json"))
            });
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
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
            request.RequestUri!.AbsolutePath.Should().Be(CompanyBaseRoute);

            var body = await request.Content!.ReadFromJsonAsync<CreateCompanyCommand>();

            body.Should().BeEquivalentTo(command);

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = JsonContent.Create(expected)
            };
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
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
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            var body = await request.Content!.ReadFromJsonAsync<UpdateCompanyCommand>();
            
            body.Should().BeEquivalentTo(command);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(expected)
            };
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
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
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());

        await apiClient.DeleteAsync(companyId);
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyHasApplications_ThrowsApiException()
    {
        var companyId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Delete);
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = JsonContent.Create(new ProblemDetails
                {
                   Status = StatusCodes.Status409Conflict,
                   Title = "Conflict"
                })
            });
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new CompanyApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
        Func<Task> act = () => apiClient.DeleteAsync(companyId);
        
        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}