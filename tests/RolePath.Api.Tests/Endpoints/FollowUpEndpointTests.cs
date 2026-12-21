using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Api.Tests.Infrastructure;
using RolePath.Application.Common;
using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Api.Tests.Endpoints;

public class FollowUpEndpointTests
{
    [Theory]
    [InlineData("GET", "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups")]
    [InlineData("POST", "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups")]
    [InlineData("GET",
        "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups/00000000-0000-0000-0000-000000000002")]
    [InlineData("PUT",
        "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups/00000000-0000-0000-0000-000000000002")]
    [InlineData("POST",
        "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups/00000000-0000-0000-0000-000000000002/complete")]
    [InlineData("POST",
        "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups/00000000-0000-0000-0000-000000000002/reopen")]
    [InlineData("DELETE",
        "/api/v1/applications/00000000-0000-0000-0000-000000000001/follow-ups/00000000-0000-0000-0000-000000000002")]
    [InlineData("GET", "/api/v1/follow-ups/outstanding")]
    public async Task FollowUpEndpoints_WhenUnauthenticated_ReturnsUnauthorized(string method, string url)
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
    public async Task Create_WithValidCommand_Returns201WithLocation()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await factory.SeedAsync(user, company, application);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        var command = new CreateFollowUpCommand(Title: "Chase recruiter", Description: null,
            DueOn: new DateOnly(2026, 12, 29));

        using var response =
            await client.PostAsJsonAsync(TestRoutes.FollowUps(application.Id), command, TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.ReadJsonAsync<FollowUpResponse>();

        result.Should().NotBeNull();
        result.Title.Should().Be(command.Title);
        result.Description.Should().Be(command.Description);
        result.DueOn.Should().Be(command.DueOn);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location.AbsolutePath.Should()
            .Be($"{TestRoutes.FollowUps(application.Id)}/{result.Id}");
    }

    [Fact]
    public async Task GetById_WhenApplicationBelongsToAnotherUser_ReturnsApplicationNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var otherUsersCompany = TestCompany.Create(otherUser.Id, "Nike");
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id);
        var otherUsersFollowUp = TestFollowUp.Create(otherUsersApplication.Id);

        await factory.SeedAsync(user, otherUser, otherUsersCompany, otherUsersApplication, otherUsersFollowUp);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response =
            await client.GetAsync(
                $"{TestRoutes.FollowUps(otherUsersApplication.Id)}/{otherUsersFollowUp.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.JobApplicationNotFound);
    }

    [Fact]
    public async Task GetById_WhenFollowUpBelongsToAnotherApplication_ReturnsFollowUpNotFound()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var requestedParent = TestJobApplication.Create(user.Id, company.Id);
        var followupsApplication = TestJobApplication.Create(user.Id, company.Id);
        var followUp = TestFollowUp.Create(followupsApplication.Id);

        await factory.SeedAsync(user, company, requestedParent, followupsApplication, followUp);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync($"{TestRoutes.FollowUps(requestedParent.Id)}/{followUp.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.ReadProblemAsync();

        problem.Should().NotBeNull();
        problem.Code().Should().Be(ApiErrorCodes.FollowUpNotFound);
    }

    [Fact]
    public async Task Update_WithValidCommand_PersistsChanges()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var followUp = TestFollowUp.Create(application.Id);

        await factory.SeedAsync(user, company, application, followUp);

        var command = new UpdateFollowUpCommand(Title: "Updated title", Description: "Updated description",
            DueOn: new DateOnly(2026, 12, 21));

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.PutAsJsonAsync($"{TestRoutes.FollowUps(application.Id)}/{followUp.Id}",
            command, TestJsonOptions.Default);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var persisted = await factory.QueryAsync(db => db.FollowUps
            .AsNoTracking()
            .SingleAsync(f => f.Id == followUp.Id));

        persisted.Title.Should().Be(command.Title);
        persisted.Description.Should().Be(command.Description);
        persisted.DueOn.Should().Be(command.DueOn);
    }

    [Fact]
    public async Task Delete_WhenOwned_RemovesFollowUp()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var followUp = TestFollowUp.Create(application.Id);

        await factory.SeedAsync(user, company, application, followUp);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.DeleteAsync($"{TestRoutes.FollowUps(application.Id)}/{followUp.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var exists = await factory.QueryAsync(db => db.FollowUps.AnyAsync(f => f.Id == followUp.Id));
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task GetOutstanding_ReturnsOnlyCurrentUsersFollowUps()
    {
        await using var factory = await RolePathApiFactory.CreateAsync();

        // In the past, so always overdue: both would be outstanding if ownership weren't checked.
        var dueOn = new DateOnly(2026, 12, 1);

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(user.Id);
        var otherUsersCompany = TestCompany.Create(otherUser.Id, "Nike");
        var application = TestJobApplication.Create(user.Id, company.Id);
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id);
        var followUp = TestFollowUp.Create(application.Id, dueOn: dueOn);
        var otherUsersFollowUp = TestFollowUp.Create(otherUsersApplication.Id, dueOn: dueOn);

        await factory.SeedAsync(user, otherUser, company, otherUsersCompany, application, otherUsersApplication,
            followUp, otherUsersFollowUp);

        using var client = factory.CreateAuthenticatedClient(user.Id);

        using var response = await client.GetAsync(TestRoutes.OutstandingFollowUps);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadJsonAsync<OutstandingFollowUpsResponse>();

        result.Should().NotBeNull();

        var allIds = result.Overdue.Concat(result.DueToday).Concat(result.Upcoming)
            .Select(f => f.Id);

        allIds.Should().Equal([followUp.Id], "outstanding follow-ups are scoped to the current user");
    }
}