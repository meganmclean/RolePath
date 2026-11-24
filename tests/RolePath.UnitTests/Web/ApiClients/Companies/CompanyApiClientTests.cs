using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Authentication;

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

        using var httpClient = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(httpClient);

        var result = await apiClient.GetAllAsync();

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

        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);

        var result = await apiClient.GetAllAsync();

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

        using var httpClient = CreateHttpClient(handler);

        var apiClient = CreateCompanyApiClient(httpClient);

        Func<Task> act = () => apiClient.GetAllAsync();
        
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

        using var client = CreateHttpClient(handler);

        var apiClient = CreateCompanyApiClient(client);

        var result = await apiClient.GetByIdAsync(companyId);

        result.Should().BeEquivalentTo(expected);
    }
    
    [Fact]
    public async Task GetByIdAsync_WhenCompanyDoesNotExist_ReturnsNull()
    {
        var companyId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{CompanyBaseRoute}/{companyId}");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });

        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);
        
        var result = await apiClient.GetByIdAsync(companyId);

        result.Should().BeNull();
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

        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);
        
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

        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);
        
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

        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);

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
        
        using var client = CreateHttpClient(handler);
        
        var apiClient = CreateCompanyApiClient(client);
        
        Func<Task> act = () => apiClient.DeleteAsync(companyId);
        
        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static HttpClient CreateHttpClient(HttpMessageHandler handler) =>
        new(handler)
        {
            BaseAddress = new Uri("https://localhost:5001")
        };
    
    private static CompanyApiClient CreateCompanyApiClient(HttpClient httpClient)
    {
        const string userId = "test-user-id";

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId)
            ],
            authenticationType: "Test");

        var principal = new ClaimsPrincipal(identity);

        var authStateProvider = Substitute.For<AuthenticationStateProvider>();

        authStateProvider.GetAuthenticationStateAsync().Returns(Task.FromResult(new AuthenticationState(principal)));
        
        var tokenService = Substitute.For<IDelegatedTokenService>();
        
        tokenService.GenerateToken(userId).Returns("test-jwt-token");

        var requestFactory = new AuthenticatedApiRequestFactory(authStateProvider, tokenService);

        return new CompanyApiClient(httpClient, requestFactory);
    }
}