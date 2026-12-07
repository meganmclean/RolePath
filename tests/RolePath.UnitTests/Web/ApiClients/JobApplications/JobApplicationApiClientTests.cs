using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Enums;
using RolePath.UnitTests.Infrastructure;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.UnitTests.Web.ApiClients.JobApplications;

/// <summary>
/// Wire-format tests for the job application client. Responses are written as literal JSON
/// (HttpResponses.RawJson) so they reflect what the API actually sends, independent of any
/// JsonSerializerOptions. Behaviour tests (routes, errors, mapping) belong in tests that use HttpResponses.Json&lt;T&gt;.
/// </summary>
public class JobApplicationApiClientTests
{
    [Fact]
    public async Task GetByIdAsync_WhenResponseHasStringEnums_DeserialisesThem()
    {
        var id = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.JobApplications}/{id}");
            
            return Task.FromResult(HttpResponses.RawJson(ApplicationJson(id)));
        });
        
        var apiClient = ApiClientTestFactory.CreateJobApplicationClient(handler);
        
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
            request.RequestUri!.AbsolutePath.Should().Be($"{TestRoutes.JobApplications}/{id}");
            
            return Task.FromResult(HttpResponses.RawJson(ApplicationJson(id)));
        });
        
        var apiClient = ApiClientTestFactory.CreateJobApplicationClient(handler);

        var result = await apiClient.GetByIdAsync(id);
        
        result.Should().NotBeNull();
        result.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task CreateAsync_ShouldSendEnumsAsStrings()
    {
        string? sentBody = null;

        var handler = new FakeHttpMessageHandler(async (request, ct) =>
        {
            request.Method.Should().Be(HttpMethod.Post);
            request.RequestUri!.AbsolutePath.Should().Be(TestRoutes.JobApplications);
            
            // Read now. The client disposes the request once SendAsync returns.
            sentBody = await request.Content!.ReadAsStringAsync(ct);

            return HttpResponses.RawJson(ApplicationJson(Guid.NewGuid()), HttpStatusCode.Created);
        });

        var apiClient = ApiClientTestFactory.CreateJobApplicationClient(handler);
        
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
    
    // The API's format for JobApplicationResponse, written out by hand.
    // See GetByIdAsync_WhenResponseHasStringEnums_DeserialisesThem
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