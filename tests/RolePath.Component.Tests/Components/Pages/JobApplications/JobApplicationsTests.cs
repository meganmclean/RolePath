using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.Pages.JobApplications;

public class JobApplicationsTests
{
    [Fact]
    public async Task WhenApplicationsExist_DisplaysApplications()
    {
        await using var context = DataGridPageContext.Create();

        var applications = new[]
        {
            ApplicationTestData.CreateResponse(jobTitle: "Developer", companyName: "Nike")
        };

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        apiClient.GetPagedAsync(
                Arg.Any<JobApplicationQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new PagedResult<JobApplicationResponse>(applications, 1, 20, 1)));

        context.Services.AddSingleton(apiClient);

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Developer");
            page.Find("tbody").TextContent.Should().Contain("Nike");
        });
    }

    [Fact]
    public async Task WhenNoApplicationsExist_DisplaysEmptyStateMessage()
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();
        
        apiClient.GetPagedAsync(Arg.Any<JobApplicationQuery>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<JobApplicationResponse>(new List<JobApplicationResponse>(), 1, 20, 0));
        
        context.Services.AddSingleton(apiClient);
        
        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        page.WaitForAssertion(() =>
        {
            page.Find(".mud-table-empty-row").TextContent.Should().Contain("No applications to display");
        });
    }
    
    [Fact]
    public async Task WhenApiConnectionFails_DisplaysErrorAlert()
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        apiClient.GetPagedAsync(
                Arg.Any<JobApplicationQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<PagedResult<JobApplicationResponse>>(
                new HttpRequestException("Connection refused")));

        context.Services.AddSingleton(apiClient);

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        page.WaitForAssertion(() =>
        {
            var alert = page.FindComponent<MudAlert>();

            alert.Instance.Severity.Should().Be(Severity.Error);
            alert.Find(".mud-alert-message").TextContent.Should()
                .Contain(ApiErrorMessages.ConnectionFailed);
        });
    }

    [Fact]
    public async Task WhenSearching_PassesSearchInputToApi()
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        apiClient.GetPagedAsync(
                Arg.Any<JobApplicationQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new PagedResult<JobApplicationResponse>([], 1, 20, 0)));

        context.Services.AddSingleton(apiClient);

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        page.Find("input[placeholder='Role or company name']").Input("Developer");

        await page.WaitForAssertionAsync(() =>
        {
            apiClient.Received().GetPagedAsync(
                Arg.Is<JobApplicationQuery>(q => q.Search == "Developer"),
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task WhenFilteringByStatus_PassesFilterToApi()
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        apiClient.GetPagedAsync(
                Arg.Any<JobApplicationQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new PagedResult<JobApplicationResponse>([], 1, 20, 0)));

        context.Services.AddSingleton(apiClient);

        var provider = context.Render<MudPopoverProvider>();

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        var statusSelect = page.FindComponent<MudSelect<ApplicationStatus>>();

        await page.InvokeAsync(() => statusSelect.Instance.OpenMenu());

        provider.WaitForAssertion(() => provider.FindAll(".mud-list-item").Should().NotBeEmpty());

        ClickItem("Applied");
        ClickItem("Interviewing");

        page.WaitForAssertionAsync(() =>
        {
            apiClient.Received().GetPagedAsync(
                Arg.Is<JobApplicationQuery>(q =>
                    q.Statuses != null
                    && q.Statuses.Count == 2
                    && q.Statuses.Contains(ApplicationStatus.Applied)
                    && q.Statuses.Contains(ApplicationStatus.Interviewing)),
                Arg.Any<CancellationToken>());
        });

        void ClickItem(string text) =>
            provider.FindAll(".mud-list-item")
                .Single(e => e.TextContent.Trim() == text)
                .Click();
    }

    [Theory]
    [InlineData(ArchiveFilter.Archived, "Archived")]
    [InlineData(ArchiveFilter.Active, "Active")]
    [InlineData(ArchiveFilter.All, "All")]
    public async Task WhenChangingArchiveFilter_PassesFilterToApi(ArchiveFilter expected, string itemText)
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        apiClient.GetPagedAsync(
                Arg.Any<JobApplicationQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new PagedResult<JobApplicationResponse>([], 1, 20, 0)));

        context.Services.AddSingleton(apiClient);

        var provider = context.Render<MudPopoverProvider>();

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        var archiveSelect = page.FindComponent<MudSelect<ArchiveFilter>>();

        await page.InvokeAsync(() => archiveSelect.Instance.OpenMenu());

        provider.WaitForAssertion(() =>
            provider.FindAll(".mud-list-item").Should().NotBeEmpty());

        provider.FindAll(".mud-list-item")
            .Single(e => e.TextContent.Trim() == itemText)
            .Click();

        page.WaitForAssertion(() =>
            apiClient.Received().GetPagedAsync(
                Arg.Is<JobApplicationQuery>(q => q.Archived == expected),
                Arg.Any<CancellationToken>()));
    }
    
    [Fact]
    public async Task WhenDeleteCompanyDialogSucceeds_RefreshesJobApplications()
    {
        await using var context = DataGridPageContext.Create();

        var apiClient = Substitute.For<IJobApplicationApiClient>();

        var application = ApplicationTestData.CreateResponse("Software Engineer");

        var otherApplication = ApplicationTestData.CreateResponse("DevOps Engineer");

        apiClient.GetPagedAsync(Arg.Any<JobApplicationQuery>(), Arg.Any<CancellationToken>())
            .Returns(
                Task.FromResult(new PagedResult<JobApplicationResponse>(
                        new List<JobApplicationResponse>(
                            [application, otherApplication]), 1, 20, 2)),
                Task.FromResult(new PagedResult<JobApplicationResponse>(
                        new List<JobApplicationResponse>(
                            [otherApplication]), 1, 20, 1)));

        apiClient.DeleteAsync(
                application.Id,
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        context.Services.AddSingleton(apiClient);

        var popoverProvider = context.Render<MudPopoverProvider>();
        var dialogProvider = context.Render<MudDialogProvider>();

        var page = context.Render<Web.Components.Pages.JobApplications.JobApplications>();

        page.WaitForAssertion(() =>
        {
            page.FindAll("tr.mud-table-row")
                .Should().Contain(r => r.TextContent.Contains("Software Engineer"));
        }, timeout: TimeSpan.FromSeconds(3));
        
        var row = page.FindAll("tr.mud-table-row")
            .Single(r => r.TextContent.Contains("Software Engineer"));

        var menuButton = row.QuerySelector(
            "button[aria-label='Application actions']");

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
            dialogProvider.FindComponents<DeleteJobApplicationDialog>()
                .Should()
                .ContainSingle();
        }, timeout: TimeSpan.FromSeconds(3));

        var dialog = dialogProvider.FindComponent<DeleteJobApplicationDialog>();

        dialog.Instance.ApplicationId.Should().Be(application.Id);

        var deleteButton = dialog.FindAll("button")
            .Single(b => b.TextContent.Trim() == "Delete");

        await deleteButton.ClickAsync();

        await deleteClickTask;
        
        page.WaitForAssertion(() =>
        {
            page.FindAll("tr.mud-table-row")
                .Should()
                .NotContain(r => r.TextContent.Contains("Software Engineer"));
            
            page.FindAll("tr.mud-table-row")
                .Should()
                .Contain(r => r.TextContent.Contains("DevOps Engineer"));
        }, timeout: TimeSpan.FromSeconds(3));

        await apiClient.Received(1).DeleteAsync(
            application.Id,
            Arg.Any<CancellationToken>());
        
        await apiClient.Received(2).GetPagedAsync(
            Arg.Any<JobApplicationQuery>(), 
            Arg.Any<CancellationToken>());
    }
}