using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.FollowUps;

namespace RolePath.Component.Tests.Components.FollowUps;

public class FollowUpListTests
{
    [Fact]
    public async Task Complete_WhenSucceeds_ShowsSuccessAndMarksCompleted()
    {
        await using var context = new ComponentTestContext();

        var applicationId = Guid.NewGuid();

        var pending = FollowUpResponses.Create(
            id: Guid.NewGuid(),
            applicationId: applicationId,
            title: "Call recruiter",
            dueOn: new DateOnly(2026, 12, 30));

        var completedUtc = new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc);

        var completed = pending with { CompletedAtUtc = completedUtc };

        context.FollowUpApiClient.GetForApplicationAsync(applicationId, Arg.Any<CancellationToken>())
            .Returns([pending]);

        context.FollowUpApiClient.CompleteAsync(applicationId, pending.Id, Arg.Any<CancellationToken>())
            .Returns(completed);

        var followUpList = context.Render<FollowUpList>(parameters => parameters
            .Add(p => p.ApplicationId, applicationId));

        var toggle = followUpList.WaitForElement("button[aria-label='Mark Call recruiter as complete']");

        await toggle.ClickAsync();

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == "Follow-up completed" && s.Severity == Severity.Success);

        followUpList.WaitForAssertion(() =>
            followUpList.FindAll("button[aria-label='Mark Call recruiter as not complete']")
                .Should().HaveCount(1));

        await context.FollowUpApiClient.Received(1).GetForApplicationAsync(applicationId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Complete_WhenApiUnreachable_ShowsErrorAndStaysPending()
    {
        await using var context = new ComponentTestContext();

        var applicationId = Guid.NewGuid();

        var pending = FollowUpResponses.Create(
            id: Guid.NewGuid(),
            applicationId: applicationId,
            title: "Call recruiter",
            dueOn: new DateOnly(2026, 12, 30));

        context.FollowUpApiClient.GetForApplicationAsync(applicationId, Arg.Any<CancellationToken>())
            .Returns([pending]);

        context.FollowUpApiClient.CompleteAsync(applicationId, pending.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var followUpList = context.Render<FollowUpList>(parameters => parameters
            .Add(p => p.ApplicationId, applicationId));

        var toggle = followUpList.WaitForElement("button[aria-label='Mark Call recruiter as complete']");

        await toggle.ClickAsync();

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == ApiErrorMessages.ConnectionFailed && s.Severity == Severity.Error);

        followUpList.WaitForAssertion(() =>
            followUpList.FindAll("button[aria-label='Mark Call recruiter as complete']")
                .Should().HaveCount(1));
    }
}