using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;

namespace RolePath.Component.Tests.Components.Pages.Companies;

public class CompaniesTests
{
    [Fact]
    public async Task WhenCompaniesExist_DisplaysCompanies()
    {
        await using var context = new ComponentTestContext();

        var companies = new[]
        {
            CompanyTestData.CreateResponse()
        };

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<CompanyResponse>>(companies));

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
            page.Find("tbody").TextContent.Should().Contain("Sydney");
        });
    }

    [Fact]
    public async Task WhenNoCompaniesExist_DisplaysEmptyStateMessage()
    {
        await using var context = new ComponentTestContext();

        var apiClient = Substitute.For<ICompanyApiClient>();

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<CompanyResponse>>([]));

        context.Services.AddSingleton(apiClient);

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() => { page.Find("tbody").TextContent.Should().Contain("No companies yet"); });
    }

    [Fact]
    public async Task WhenApiFails_DisplaysErrorMessageAndTryAgain()
    {
        await using var context = new ComponentTestContext();

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            page.Markup.Should().Contain(ApiErrorMessages.ConnectionFailed);

            page.FindAll("button").Should().Contain(button => button.TextContent.Contains("Try again"));

            page.Markup.Should().NotContain("No companies yet");
        });
    }

    [Fact]
    public async Task WhenRetrySucceeds_DisplaysCompanies()
    {
        var companies = new[]
        {
            CompanyTestData.CreateResponse()
        };

        await using var context = new ComponentTestContext();

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromException<IReadOnlyList<CompanyResponse>>(
                new HttpRequestException("Connection refused")),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>(companies));

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
            page.Markup.Should().Contain(ApiErrorMessages.ConnectionFailed));

        var tryAgainButton = page.FindAll("button")
            .Single(button => button.TextContent.Contains("Try again"));
        tryAgainButton.Click();

        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
            page.Find("tbody").TextContent.Should().Contain("Sydney");

            page.Markup.Should().NotContain(ApiErrorMessages.ConnectionFailed);
        });

        await context.CompanyApiClient.Received(2).GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenLoadingCompanies_DisplaysLoadingIndicator()
    {
        await using var context = new ComponentTestContext();

        var pendingRequest = new TaskCompletionSource<IReadOnlyList<CompanyResponse>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>()).Returns(pendingRequest.Task);

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-progress-linear").Should().NotBeNull();
            page.Markup.Should().NotContain("No companies yet");
        });

        pendingRequest.SetResult([]);

        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-progress-linear").Should().BeEmpty();
            page.Markup.Should().Contain("No companies yet");
        });
    }

    [Fact]
    public async Task WhenAddCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = new ComponentTestContext();

        var company = CompanyTestData.CreateResponse();

        var otherCompany = CompanyTestData.CreateResponse() with
        {
            Name = "Nike", WebsiteUrl = "https://nike.com", Location = "Perth"
        };

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company, otherCompany])
        );

        var dialogReference = Substitute.For<IDialogReference>();

        dialogReference.Result.Returns(Task.FromResult<DialogResult?>(DialogResult.Ok(true)));

        var dialogService = Substitute.For<IDialogService>();

        dialogService.ShowAsync<AddEditCompanyDialog>("Add Company").Returns(Task.FromResult(dialogReference));

        context.Services.AddSingleton(dialogService);

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
            page.Find("tbody").TextContent.Should().NotContain("Nike");
        });

        var addButton = page.FindAll("button").Single(b => b.TextContent.Trim() == "Add Company");

        addButton.Click();

        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
            page.Find("tbody").TextContent.Should().Contain("Nike");
        });

        await dialogService.Received(1).ShowAsync<AddEditCompanyDialog>("Add Company");
        await context.CompanyApiClient.Received(2).GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenAddCompanyDialogIsCancelled_DoesNotRefreshCompanies()
    {
        await using var context = new ComponentTestContext();

        var company = CompanyTestData.CreateResponse();

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company])
        );

        var dialogReference = Substitute.For<IDialogReference>();
        dialogReference.Result.Returns(Task.FromResult<DialogResult?>(DialogResult.Cancel()));

        var dialogService = Substitute.For<IDialogService>();
        dialogService.ShowAsync<AddEditCompanyDialog>("Add Company").Returns(Task.FromResult(dialogReference));

        context.Services.AddSingleton(dialogService);

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            var rows = page.FindAll("tbody tr");

            rows.Should().ContainSingle();

            rows[0].TextContent.Should().Contain("Lego");
        });

        var addButton = page.FindAll("button").Single(b => b.TextContent.Trim() == "Add Company");

        addButton.Click();

        await context.CompanyApiClient.Received(1).GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>());

        var rows = page.FindAll("tbody tr");

        rows.Should().ContainSingle();
        rows[0].TextContent.Should().Contain("Lego");
    }

    [Fact]
    public async Task WhenEditCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = new ComponentTestContext();

        var original = CompanyTestData.CreateResponse();

        var updated = original with { Name = "Lego Australia" };

        context.CompanyApiClient.GetAllAsync(CompanyTestData.CreateQuery(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([original]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([updated]));

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.Render<MudDialogProvider>();

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
            page.FindAll("tr.mud-table-row")
                .Should()
                .Contain(r => r.TextContent.Contains("Lego")));

        var row = page.FindAll("tr.mud-table-row")
            .Single(r => r.TextContent.Trim().Contains("Lego"));

        var menuButton = row.QuerySelector("button[aria-label='Company actions']");

        menuButton.Should().NotBeNull();

        await menuButton.ClickAsync();

        var editItem = popoverProvider.FindAll(".mud-menu-item")
            .Single(i => i.TextContent.Contains("Edit"));

        var editClickTask = editItem.ClickAsync();

        var dialog = dialogProvider.FindComponent<AddEditCompanyDialog>();

        dialog.Instance.Company!.Id.Should().Be(original.Id);

        var saveButton = dialog.FindAll("button")
            .Single(b => b.TextContent.Trim() == "Save changes");

        await saveButton.ClickAsync();

        await editClickTask;

        page.WaitForAssertion(() =>
        {
            var grid = page.Find("tbody").TextContent;
            grid.Should().Contain("Lego Australia");
            grid.Should().NotContain("Lego</td>");
        });

        await context.CompanyApiClient.Received(2).GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>());
    }


    [Fact]
    public async Task WhenDeleteCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = new ComponentTestContext();

        var company = CompanyTestData.CreateResponse("Lego");

        var otherCompany = CompanyTestData.CreateResponse("Nike");

        context.CompanyApiClient.GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>()).Returns(
            Task.FromResult<IReadOnlyList<CompanyResponse>>([company, otherCompany]),
            Task.FromResult<IReadOnlyList<CompanyResponse>>([otherCompany]));

        context.CompanyApiClient.DeleteAsync(
                company.Id,
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.Render<MudDialogProvider>();

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
        {
            page.FindAll("tr.mud-table-row")
                .Should()
                .Contain(r => r.TextContent.Contains("Lego"));

            page.FindAll("tr.mud-table-row")
                .Should()
                .Contain(r => r.TextContent.Contains("Nike"));
        });

        var row = page.FindAll("tr.mud-table-row")
            .Single(r => r.TextContent.Contains("Lego"));

        var menuButton = row.QuerySelector(
            "button[aria-label='Company actions']");

        menuButton.Should().NotBeNull();

        await menuButton.ClickAsync();

        popoverProvider.WaitForAssertion(() =>
        {
            popoverProvider.FindAll(".mud-menu-item")
                .Should()
                .ContainSingle(item => item.TextContent.Contains("Delete"));
        });

        var deleteItem = popoverProvider.FindAll(".mud-menu-item")
            .Single(item => item.TextContent.Contains("Delete"));

        var deleteClickTask = deleteItem.ClickAsync();

        dialogProvider.WaitForAssertion(() =>
        {
            dialogProvider.FindComponents<DeleteCompanyDialog>()
                .Should()
                .ContainSingle();
        }, timeout: TimeSpan.FromSeconds(3));

        var dialog = dialogProvider.FindComponent<DeleteCompanyDialog>();

        dialog.Instance.CompanyId.Should().Be(company.Id);

        var deleteButton = dialog.FindAll("button")
            .Single(b => b.TextContent.Trim() == "Delete");

        await deleteButton.ClickAsync();

        await deleteClickTask;

        page.WaitForAssertion(() =>
        {
            page.FindAll("tr.mud-table-row")
                .Should()
                .NotContain(r => r.TextContent.Contains("Lego"));

            page.FindAll("tr.mud-table-row")
                .Should()
                .Contain(r => r.TextContent.Contains("Nike"));
        }, timeout: TimeSpan.FromSeconds(3));

        await context.CompanyApiClient.Received(1).DeleteAsync(
            company.Id,
            Arg.Any<CancellationToken>());

        await context.CompanyApiClient.Received(2).GetAllAsync(
            Arg.Any<CompanyQuery>(),
            Arg.Any<CancellationToken>());
    }
}