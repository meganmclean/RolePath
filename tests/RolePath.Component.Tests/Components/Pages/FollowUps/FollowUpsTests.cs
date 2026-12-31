using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.FollowUps.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Web.ApiClients;

namespace RolePath.Component.Tests.Components.Pages.FollowUps;

public class FollowUpsTests
{
    [Fact]
    public async Task Complete_WhenSucceeds_RemovesItemAndShowsSuccess()
    {
        await using var context = new ComponentTestContext();

        var toComplete = OutstandingFollowUpResponses.Create(
            dueOn: new DateOnly(2026, 12, 20),
            title: "Call recruiter");

        var toKeep = OutstandingFollowUpResponses.Create(
            dueOn: new DateOnly(2026, 12, 23),
            title: "Email recruiter");

        var completed = FollowUpResponses.Create(
            id: toComplete.Id,
            applicationId: toComplete.JobApplicationId,
            title: toComplete.Title,
            dueOn: toComplete.DueOn,
            completedAtUtc: new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc)
        );

        context.FollowUpApiClient.GetOutstandingAsync(Arg.Any<CancellationToken>())
            .Returns(new OutstandingFollowUpsResponse(
                Overdue: [toComplete, toKeep],
                DueToday: [],
                Upcoming: []));

        context.FollowUpApiClient.CompleteAsync(toComplete.JobApplicationId, toComplete.Id,
                Arg.Any<CancellationToken>())
            .Returns(completed);

        var page = context.Render<RolePath.Web.Components.Pages.FollowUps.FollowUps>();

        page.WaitForAssertion(() =>
        {
            page.FindAll("h6")
                .Select(h => h.TextContent.Trim())
                .Should().Contain("Overdue (2)");

            page.FindAll(CompleteButton(toKeep.Title))
                .Should().HaveCount(1);

            page.FindAll(CompleteButton(toComplete.Title))
                .Should().HaveCount(1);
        });

        var button = page.Find(CompleteButton(toComplete.Title));

        await button.ClickAsync();

        var snackbars = context.Services.GetRequiredService<ISnackbar>();

        page.WaitForAssertion(() =>
        {
            snackbars.ShownSnackbars.Should().ContainSingle(s =>
                s.Message == "Follow-up completed" && s.Severity == Severity.Success);

            page.FindAll("h6")
                .Select(h => h.TextContent.Trim())
                .Should().Contain("Overdue (1)");

            page.FindAll(CompleteButton(toKeep.Title))
                .Should().HaveCount(1);

            page.FindAll(CompleteButton(toComplete.Title))
                .Should().BeEmpty();
        });

        await context.FollowUpApiClient.Received(1).GetOutstandingAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Complete_WhenApiUnreachable_ShowsErrorAndKeepsItem()
    {
        await using var context = new ComponentTestContext();

        var toKeep = OutstandingFollowUpResponses.Create(
            dueOn: new DateOnly(2026, 12, 23),
            title: "Email recruiter");

        var toComplete = OutstandingFollowUpResponses.Create(
            dueOn: new DateOnly(2026, 12, 20),
            title: "Call recruiter");

        context.FollowUpApiClient.GetOutstandingAsync(Arg.Any<CancellationToken>())
            .Returns(new OutstandingFollowUpsResponse(
                Overdue: [toComplete, toKeep],
                DueToday: [],
                Upcoming: []));

        context.FollowUpApiClient.CompleteAsync(toComplete.JobApplicationId, toComplete.Id,
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var page = context.Render<RolePath.Web.Components.Pages.FollowUps.FollowUps>();

        page.WaitForAssertion(() =>
        {
            page.FindAll("h6")
                .Select(h => h.TextContent.Trim())
                .Should().Contain("Overdue (2)");

            page.FindAll(CompleteButton(toKeep.Title))
                .Should().HaveCount(1);

            page.FindAll(CompleteButton(toComplete.Title))
                .Should().HaveCount(1);
        });

        var button = page.Find(CompleteButton(toComplete.Title));

        await button.ClickAsync();

        var snackbars = context.Services.GetRequiredService<ISnackbar>();

        page.WaitForAssertion(() =>
        {
            snackbars.ShownSnackbars.Should().ContainSingle(s =>
                s.Message == ApiErrorMessages.ConnectionFailed && s.Severity == Severity.Error);

            page.FindAll("h6")
                .Select(h => h.TextContent.Trim())
                .Should().Contain("Overdue (2)");

            page.FindAll(CompleteButton(toKeep.Title))
                .Should().HaveCount(1);

            page.FindAll(CompleteButton(toComplete.Title))
                .Should().HaveCount(1);
        });

        await context.FollowUpApiClient.Received(1).GetOutstandingAsync(Arg.Any<CancellationToken>());
    }

    private static string CompleteButton(string title) =>
        $"button[aria-label='Mark {title} as complete']";
}