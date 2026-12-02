using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.UnitTests.Web.ApiClients.JobApplications;

public class JobApplicationApiClientTests
{
    private const string ApplicationsBaseRoute = "/api/v1/applications";

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetByIdAsync_WhenResponseHasStringEnums_DeserialisesThem()
    {
        var id = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{ApplicationsBaseRoute}/{id}");
            
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, ApplicationJson(id)));
        });
        
        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new JobApplicationApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
        var result = await apiClient.GetByIdAsync(id);
        
        result.Should().NotBeNull();
        result.Status.Should().Be(ApplicationStatus.Applied);
        result.WorkArrangement.Should().Be(WorkArrangement.Remote);
        result.EmploymentType.Should().Be(EmploymentType.FullTime);
        result.SalaryPeriod.Should().Be(SalaryPeriod.Annual);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldSerialiseTimestampsAsUtc()
    {
        var id = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{ApplicationsBaseRoute}/{id}");
            
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, ApplicationJson(id)));
        });
        
        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        using var response = await client.GetAsync($"{ApplicationsBaseRoute}/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        var root = json.RootElement;

        root.GetProperty("createdAtUtc").GetString().Should().EndWith("Z");
        root.GetProperty("updatedAtUtc").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task CreateAsync_ShouldSendEnumsAsStrings()
    {
        string? sentBody = null;

        var handler = new FakeHttpMessageHandler(async (request, ct) =>
        {
            request.Method.Should().Be(HttpMethod.Post);
            request.RequestUri!.AbsolutePath.Should().Be(ApplicationsBaseRoute);
            
            // Read now. The client disposes the request once SendAsync returns.
            sentBody = await request.Content!.ReadAsStringAsync(ct);

            return JsonResponse(HttpStatusCode.Created, ApplicationJson(Guid.NewGuid()));
        });

        using var client = ApiClientTestFactory.CreateHttpClient(handler);

        var apiClient = new JobApplicationApiClient(client, ApiClientTestFactory.CreateRequestFactory());
        
        var command = new CreateJobApplicationCommand(
            CompanyId: Guid.NewGuid(),
            JobTitle: "Software Engineer",
            JobUrl: null, 
            Location: null, 
            WorkArrangement.Remote, 
            EmploymentType.FullTime, 
            AppliedOn: null,
            SalaryMin: 90000,
            SalaryMax: 110000,
            SalaryCurrency: "AUD", 
            SalaryPeriod: SalaryPeriod.Annual,
            Notes: null);
        
        await apiClient.CreateAsync(command);
        
        sentBody.Should().NotBeNull();
        
        using var json = JsonDocument.Parse(sentBody);
        var root = json.RootElement;
        
        root.GetProperty("workArrangement").GetString().Should().Be("Remote");
        root.GetProperty("employmentType").GetString().Should().Be("FullTime");
        root.GetProperty("salaryPeriod").GetString().Should().Be("Annual");
    }
    
    private static string ApplicationJson(Guid id) => $$"""
        {
            "id": "{{id}}",
            "companyId": "{{Guid.NewGuid()}}",
            "companyName": "Lego",
            "jobTitle": "Software Developer",
            "jobUrl": null,
            "location": "Perth",
            "workArrangement": "Remote",
            "employmentType": "FullTime",
            "status": "Applied",
            "appliedOn": "2026-11-20",
            "salaryMin": 90000,
            "salaryMax": 110000,
            "salaryCurrency": "AUD",
            "salaryPeriod": "Annual",
            "notes": null,
            "isArchived": false,
            "createdAtUtc": "2026-11-01T00:00:00Z",
            "updatedAtUtc": "2026-11-20T00:00:00Z",
            "version": "{{Guid.NewGuid()}}"
        }
        """;
}