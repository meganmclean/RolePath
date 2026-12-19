using System.Net;
using FluentAssertions;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Application.Common;
using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Api.Tests.Endpoints;

public class InterviewEndpointTests
{
    private static readonly DateTime ScheduledStart = new(2016, 12, 20, 1, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("GET", "/api/v1/applications/00000000-0000-0000-0000-000000000001/interviews")]
    [InlineData("GET", "/api/v1/applications/00000000-0000-0000-0000-000000000001/interviews/00000000-0000-0000-0000-000000000002")]
    [InlineData("POST", "/api/v1/applications/00000000-0000-0000-0000-000000000001/interviews")]
    [InlineData("PUT", "/api/v1/applications/00000000-0000-0000-0000-000000000001/interviews/00000000-0000-0000-0000-000000000002")]
    [InlineData("DELETE", "/api/v1/applications/00000000-0000-0000-0000-000000000001/interviews/00000000-0000-0000-0000-000000000002")]
    public async Task InterviewEndpoints_WhenUnauthenticated_ReturnsUnauthorized(string method, string url)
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
    public async Task Create_WithValidCommand_ReturnsCreatedWithValidLocation()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var command = new CreateInterviewCommand(
            InterviewType: InterviewType.Phone,
            ScheduledStartUtc: ScheduledStart,
            DurationMinutes: 10,
            Interviewer: "Bert",
            LocationOrMeetingUrl: null,
            Notes: null);

        using var response = await client.PostAsJsonAsync(TestRoutes.Interviews(application.Id), command, options: TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.ReadJsonAsync<InterviewResponse>();

        result.Should().NotBeNull();
        result.JobApplicationId.Should().Be(application.Id);
        result.ScheduledStartUtc.Should().Be(command.ScheduledStartUtc);
        result.InterviewType.Should().Be(command.InterviewType);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location.AbsolutePath.Should()
            .Be($"{TestRoutes.Interviews(result.JobApplicationId)}/{result.Id}");
    }

    [Fact]
    public async Task GetById_WhenApplicationOwnedByAnotherUser_ReturnsJobApplicationNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("Other@example.com");
        var otherUsersCompany = TestCompany.Create(otherUser.Id);
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id);
        var otherUsersInterview = TestInterview.Create(otherUsersApplication.Id);

        await factory.SeedAsync(user, otherUser, otherUsersCompany, otherUsersApplication, otherUsersInterview);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync($"{TestRoutes.Interviews(otherUsersApplication.Id)}/{otherUsersInterview.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.JobApplicationNotFound);
    }

    [Fact]
    public async Task GetById_WhenInterviewUnderAnotherApplication_ReturnsJobApplicationNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var applicationA = TestJobApplication.Create(user.Id, company.Id);
        var applicationB = TestJobApplication.Create(user.Id, company.Id);
        var interviewForA = TestInterview.Create(applicationA.Id);

        await factory.SeedAsync(user, company, applicationA, applicationB, interviewForA);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync($"{TestRoutes.Interviews(applicationB.Id)}/{interviewForA.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.InterviewNotFound);
    }

    [Fact]
    public async Task GetForApplication_WhenOwnedByAnotherUser_ReturnsNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var otherUsersCompany = TestCompany.Create(otherUser.Id);
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id);
        var otherUsersInterview = TestInterview.Create(otherUsersApplication.Id);

        await factory.SeedAsync(user, otherUser, otherUsersCompany, otherUsersApplication, otherUsersInterview);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync(TestRoutes.Interviews(otherUsersApplication.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.JobApplicationNotFound);
    }
}