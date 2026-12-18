using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Pages.JobApplications;
using RolePath.Web.Formatting;

namespace RolePath.Component.Tests.Components.Pages.JobApplications;

public class ApplicationsBoardTests
{
    private const string MenuLabel = "Move Platform Engineer at Lego";

    [Fact]
    public async Task Move_WhenSucceeds_MovesCardToTargetStatus()
    {
        await using var context = new ComponentTestContext();

        var card = BoardCardResponses.Create(jobTitle: "Platform Engineer", companyName: "Lego",
            status: ApplicationStatus.Interested);

        context.JobApplicationApiClient.GetBoardAsync(Arg.Any<CancellationToken>())
            .Returns([card]);

        context.JobApplicationApiClient
            .ChangeStatusAsync(card.Id, Arg.Any<ChangeJobApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(JobApplicationResponses.Create(status: ApplicationStatus.Applied));

        var popoverProvider = context.Render<MudPopoverProvider>();

        var page = context.Render<ApplicationsBoard>();

        page.WaitForAssertion(() =>
        {
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer");
        });

        await page.ChooseMenuItemAsync(popoverProvider, MenuLabel,
            EnumDisplay.Humanise(ApplicationStatus.Applied));

        page.WaitForAssertion(() =>
        {
            Column(page, ApplicationStatus.Applied).TextContent.Should().Contain("Platform Engineer");
            Column(page, ApplicationStatus.Interested).TextContent.Should().NotContain("Platform Engineer");
        });
    }

    [Fact]
    public async Task Move_WhenNonTerminal_SendsCommandWithOriginalVersion()
    {
        await using var context = new ComponentTestContext();

        var originalVersion = Guid.NewGuid();
        var card = BoardCardResponses.Create(jobTitle: "Platform Engineer", companyName: "Lego",
            status: ApplicationStatus.Interested, version: originalVersion);

        context.JobApplicationApiClient.GetBoardAsync(Arg.Any<CancellationToken>())
            .Returns([card]);

        context.JobApplicationApiClient.ChangeStatusAsync(card.Id, Arg.Any<ChangeJobApplicationStatusCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(JobApplicationResponses.Create(status: ApplicationStatus.Applied));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<ApplicationsBoard>();

        page.WaitForAssertion(() =>
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer"));

        await page.ChooseMenuItemAsync(popoverProvider, MenuLabel,
            EnumDisplay.Humanise(ApplicationStatus.Applied));

        await context.JobApplicationApiClient.Received(1).ChangeStatusAsync(
            card.Id,
            new ChangeJobApplicationStatusCommand(
                Status: ApplicationStatus.Applied,
                Version: originalVersion,
                AppliedOn: null,
                Note: null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Move_WhenApiUnreachable_RollsBackAndShowsError()
    {
        await using var context = new ComponentTestContext();

        var card = BoardCardResponses.Create(jobTitle: "Platform Engineer", companyName: "Lego",
            status: ApplicationStatus.Interested);

        context.JobApplicationApiClient.GetBoardAsync(Arg.Any<CancellationToken>())
            .Returns([card]);

        context.JobApplicationApiClient.ChangeStatusAsync(card.Id, Arg.Any<ChangeJobApplicationStatusCommand>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<ApplicationsBoard>();

        page.WaitForAssertion(() =>
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer"));

        await page.ChooseMenuItemAsync(popoverProvider, MenuLabel,
            EnumDisplay.Humanise(ApplicationStatus.Applied));

        page.WaitForAssertion(() =>
        {
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer");
            Column(page, ApplicationStatus.Applied).TextContent.Should().NotContain("Platform Engineer");
        });

        context.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(s =>
            s.Message == ApiErrorMessages.ConnectionFailed && s.Severity == Severity.Error);
    }

    [Fact]
    public async Task Move_WhenTerminalDialogCancelled_RollsBackWithoutCallingApi()
    {
        await using var context = new ComponentTestContext();

        var card = BoardCardResponses.Create(jobTitle: "Platform Engineer", companyName: "Lego",
            status: ApplicationStatus.Interested);

        context.JobApplicationApiClient.GetBoardAsync(Arg.Any<CancellationToken>())
            .Returns([card]);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.RenderDialogProvider();
        var page = context.Render<ApplicationsBoard>();

        page.WaitForAssertion(() =>
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer"));

        var menuItem = await page.OpenMenuItemAsync(popoverProvider, MenuLabel,
            EnumDisplay.Humanise(ApplicationStatus.Withdrawn));
        var moving = menuItem.ClickAsync();

        dialogProvider.WaitForElement(".mud-dialog-actions");

        Column(page, ApplicationStatus.Withdrawn).TextContent.Should().Contain("Platform Engineer");

        await dialogProvider.DialogButton("Cancel").ClickAsync();
        await moving;

        page.WaitForAssertion(() =>
        {
            Column(page, ApplicationStatus.Interested).TextContent.Should().Contain("Platform Engineer");
            Column(page, ApplicationStatus.Withdrawn).TextContent.Should().NotContain("Platform Engineer");
        });

        await context.JobApplicationApiClient.DidNotReceive().ChangeStatusAsync(Arg.Any<Guid>(),
            Arg.Any<ChangeJobApplicationStatusCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Move_WhenFinished_EnablesCardMenuAgain()
    {
        await using var context = new ComponentTestContext();

        var card = BoardCardResponses.Create(jobTitle: "Platform Engineer", companyName: "Lego",
            status: ApplicationStatus.Interested);

        context.JobApplicationApiClient.GetBoardAsync(Arg.Any<CancellationToken>())
            .Returns([card]);

        var response = new TaskCompletionSource<JobApplicationResponse>();

        context.JobApplicationApiClient.ChangeStatusAsync(card.Id, Arg.Any<ChangeJobApplicationStatusCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(response.Task);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var page = context.Render<ApplicationsBoard>();

        page.WaitForAssertion(() =>
            page.Find($"button[aria-label='{MenuLabel}']").HasAttribute("disabled").Should().BeFalse());

        var menuItem =
            await page.OpenMenuItemAsync(popoverProvider, MenuLabel, EnumDisplay.Humanise(ApplicationStatus.Applied));
        var moving = menuItem.ClickAsync();

        page.WaitForAssertion(() =>
            page.Find($"button[aria-label='{MenuLabel}']").HasAttribute("disabled").Should().BeTrue());

        response.SetResult(JobApplicationResponses.Create(status: ApplicationStatus.Applied));

        await moving;

        page.WaitForAssertion(() =>
            page.Find($"button[aria-label='{MenuLabel}']").HasAttribute("disabled").Should().BeFalse());
    }

    private static IElement Column(IRenderedComponent<ApplicationsBoard> page, ApplicationStatus status) =>
        page.Find($"[data-status='{status}']");
}