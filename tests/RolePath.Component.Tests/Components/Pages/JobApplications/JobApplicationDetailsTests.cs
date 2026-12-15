using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Pages.JobApplications;
using RolePath.Web.Formatting;

namespace RolePath.Component.Tests.Components.Pages.JobApplications;

public class JobApplicationDetailsTests
{
    [Fact]
    public async Task Load_WhenPending_ShowsProgressThenDetails()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(jobTitle: "Platform Engineer");

        var pending = new TaskCompletionSource<JobApplicationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(pending.Task);

        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        page.FindComponents<MudProgressCircular>().Should().ContainSingle();
        page.Markup.Should().NotContain("Platform Engineer");

        pending.SetResult(application);

        page.WaitForAssertion(() =>
        {
            page.FindComponents<MudProgressCircular>().Should().BeEmpty();
            page.FindComponents<MudAlert>().Should().BeEmpty();
            page.Markup.Should().Contain("Platform Engineer");
        });
    }

    [Fact]
    public async Task Load_WhenConnectionFails_RetryShowsDetails()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create("Platform Engineer");

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<JobApplicationResponse>(new HttpRequestException("Connection refused")),
                _ => Task.FromResult(application));

        var page = context.Render<JobApplicationDetails>(parameters
            => parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
        {
            page.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ConnectionFailed);
            page.Markup.Should().NotContain("Platform Engineer");
        });

        page.FindComponents<MudProgressCircular>().Should().BeEmpty();

        var retryButton = page.FindAll("button").Single(b => b.TextContent.Trim() == "Try again");

        await retryButton.ClickAsync();

        page.WaitForAssertion(() =>
        {
            page.Markup.Should().Contain("Platform Engineer");
            page.FindAll(".mud-alert").Should().BeEmpty();
        });

        await context.JobApplicationApiClient.Received(2).GetByIdAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Load_WhenNotFound_RequestsNotFoundPage()
    {
        await using var context = new ComponentTestContext();

        var navManager = context.Services.GetRequiredService<BunitNavigationManager>();

        var notFoundCalled = false;
        navManager.OnNotFound += (_, _) => notFoundCalled = true;

        var application = JobApplicationResponses.Create("Platform Engineer");

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.NotFound, ApiErrorCodes.JobApplicationNotFound, null, null));

        var page = context.Render<JobApplicationDetails>(parameters
            => parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() => { notFoundCalled.Should().BeTrue(); });
    }

    [Fact]
    public async Task Load_WhenUnexpectedErrorHasTraceId_ShowsReference()
    {
        var traceId = "abc";

        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create("Platform Engineer");

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError, null,
                traceId));

        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
        {
            page.FindComponent<MudAlert>().Should().NotBeNull();
            page.FindAll(".mud-alert").Should().ContainSingle(a => a.TextContent.Contains($"Reference: {traceId}"));

            page.FindComponents<MudProgressCircular>().Should().BeEmpty();
        });
    }

    [Fact]
    public async Task Archive_WhenSucceeds_ShowsArchivedAndConfirms()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create();
        var archived = application with { IsArchived = true };

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.ArchiveAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(archived);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        await page.ChooseMenuItemAsync(popoverProvider, "Application actions", "Archive");

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == "Application archived" && s.Severity == Severity.Success);

        await context.JobApplicationApiClient.Received(1).ArchiveAsync(application.Id, Arg.Any<CancellationToken>());

        page.WaitForAssertion(() =>
            page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Archived"));
    }

    [Fact]
    public async Task Archive_WhenApiFails_ShowsErrorAndKeepsDetails()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create();

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.ArchiveAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        await page.ChooseMenuItemAsync(popoverProvider, "Application actions", "Archive");

        var snackbars = context.Services.GetRequiredService<ISnackbar>();

        page.WaitForAssertion(() =>
        {
            snackbars.ShownSnackbars.Should().ContainSingle(s =>
                s.Message == ApiErrorMessages.ConnectionFailed && s.Severity == Severity.Error);
        });

        page.Markup.Should().Contain(application.JobTitle);
        page.FindAll(".mud-chip").Should().NotContain(c => c.TextContent.Trim() == "Archived");
        page.FindComponents<MudAlert>().Should().BeEmpty();

        await context.JobApplicationApiClient.Received(1).ArchiveAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Restore_WhenSucceeds_ShowsActiveAndConfirms()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(isArchived: true);
        var restored = application with { IsArchived = false };

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.RestoreAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(restored);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
            page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Archived"));

        await page.ChooseMenuItemAsync(popoverProvider, "Application actions", "Restore");

        page.WaitForAssertion(() =>
            page.FindAll(".mud-chip").Should().NotContain(c => c.TextContent.Trim() == "Archived"));

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == "Application restored" && s.Severity == Severity.Success);

        await context.JobApplicationApiClient.Received(1)
            .RestoreAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Restore_WhenApiFails_ShowsErrorAndKeepsDetails()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(isArchived: true);

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.RestoreAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        await page.ChooseMenuItemAsync(popoverProvider, "Application actions", "Restore");

        var snackbars = context.Services.GetRequiredService<ISnackbar>();

        page.WaitForAssertion(() =>
        {
            snackbars.ShownSnackbars.Should().ContainSingle(s =>
                s.Message == ApiErrorMessages.ConnectionFailed && s.Severity == Severity.Error);
        });

        page.Markup.Should().Contain(application.JobTitle);
        page.FindAll(".mud-chip").Should().Contain(c => c.TextContent.Trim() == "Archived");
        page.FindComponents<MudAlert>().Should().BeEmpty();

        await context.JobApplicationApiClient.Received(1).RestoreAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_WhenSucceeds_UpdatesStatusAndTimeline()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(status: ApplicationStatus.Interested);

        var applied = application with
        {
            Status = ApplicationStatus.Applied,
            AppliedOn = context.Clock.Today,
            Version = Guid.NewGuid()
        };

        var created = StatusHistoryEntries.Create();
        var changed = StatusHistoryEntries.Create(fromStatus: ApplicationStatus.Interested,
            toStatus: ApplicationStatus.Applied);

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.GetStatusHistoryAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns([created], [created, changed]);
        context.JobApplicationApiClient.ChangeStatusAsync(application.Id,
                Arg.Any<ChangeJobApplicationStatusCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(applied);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.RenderDialogProvider();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Interested");
            page.Find(".mud-timeline").TextContent.Should().Contain("Created");
        });

        page.Find(".mud-timeline").TextContent.Should().NotContain("Interested → Applied");

        await ChangeStatusViaDialogAsync(page, popoverProvider, dialogProvider, ApplicationStatus.Applied);
        
        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Applied");
            page.Find(".mud-timeline").TextContent.Should().Contain("Interested → Applied");
        });

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == "Application status updated successfully" && s.Severity == Severity.Success);

        var today = context.Clock.Today;
        
        await context.JobApplicationApiClient.Received(1).ChangeStatusAsync(
            application.Id,
            Arg.Is<ChangeJobApplicationStatusCommand>(c =>
                c.Status == ApplicationStatus.Applied &&
                c.Version == application.Version &&
                c.AppliedOn == today),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_WhenConflict_ShowsReloadMessageAndKeepsStatus()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(status: ApplicationStatus.Interested);

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(application);
        context.JobApplicationApiClient.ChangeStatusAsync(application.Id, Arg.Any<ChangeJobApplicationStatusCommand>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.ConcurrencyConflict, null, null));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.RenderDialogProvider();
        var page = context.Render<JobApplicationDetails>(parameters =>
            parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
            page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Interested"));

        await ChangeStatusViaDialogAsync(page, popoverProvider, dialogProvider, ApplicationStatus.Applied);

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == ApiErrorMessages.ForCode(ApiErrorCodes.ConcurrencyConflict) &&
            s.Severity == Severity.Error);

        page.FindAll(".mud-chip").Should().ContainSingle(c => c.TextContent.Trim() == "Interested");

        await context.JobApplicationApiClient.Received(1).GetByIdAsync(application.Id, Arg.Any<CancellationToken>());
    }
    
    private static async Task ChangeStatusViaDialogAsync(IRenderedComponent<JobApplicationDetails> page,
        IRenderedComponent<MudPopoverProvider> popoverProvider, IRenderedComponent<MudDialogProvider> dialogProvider,
        ApplicationStatus target)
    {
        var label = EnumDisplay.Humanise(target);

        var menuItem = await page.OpenMenuItemAsync(popoverProvider, "Change status", label);
        var changing = menuItem.ClickAsync();

        dialogProvider.WaitForElement(".mud-dialog-actions");
        await dialogProvider.DialogButton($"Move to {label}").ClickAsync();

        await changing;
    }
}