using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;
using RolePath.Component.Tests.TestInfrastructure;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;

namespace RolePath.Component.Tests.Components.Pages.Companies;

public class CompaniesPageTests
{
    [Fact]
    public async Task WhenCompaniesExist_DisplaysCompanies()
    {
        await using var context = CreateContext();
        
        var companies = new[]
        {
            CompanyTestData.CreateCompanyResponse()
        };

        var apiClient = Substitute.For<ICompanyApiClient>();
        
        apiClient.GetAllAsync()
            .Returns(Task.FromResult<IReadOnlyList<CompanyResponse>>(companies));
        
        context.Services.AddSingleton<ICompanyApiClient>(apiClient);
        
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
        await using var context = CreateContext();
        
        var apiClient = Substitute.For<ICompanyApiClient>();
        
        apiClient.GetAllAsync().Returns(Task.FromResult<IReadOnlyList<CompanyResponse>>([]));
        
        context.Services.AddSingleton(apiClient);
        
        var page = context.Render<Web.Components.Pages.Companies.Companies>();
        
        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("There are no companies yet.");
        });
    }

    [Fact]
    public async Task WhenApiFails_DisplaysErrorMessageAndTryAgain()
    {
        await using var context = CreateContext();
        
        var apiClient = Substitute.For<ICompanyApiClient>();

        apiClient.GetAllAsync().ThrowsAsync(new HttpRequestException("Connection refused"));

        context.Services.AddSingleton(apiClient);
        
        var page = context.Render<Web.Components.Pages.Companies.Companies>();
        
        page.WaitForAssertion(() =>
        {
            page.Markup.Should().Contain("Unable to communicate with the server. Please try again.");
            
            page.FindAll("button").Should().Contain(button => button.TextContent.Contains("Try again"));

            page.Markup.Should().NotContain("There are no companies yet.");
        });
    }

    [Fact]
    public async Task WhenRetrySucceeds_DisplaysCompanies()
    {
        var companies = new[]
        {
            CompanyTestData.CreateCompanyResponse()
        };
        
        await using var context = CreateContext();
        
        var apiClient = Substitute.For<ICompanyApiClient>();

        apiClient.GetAllAsync().Returns(
            _ => Task.FromException<IReadOnlyList<CompanyResponse>>(
                new HttpRequestException("Connection refused")),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>(companies));

        context.Services.AddSingleton(apiClient);
        
        var page = context.Render<Web.Components.Pages.Companies.Companies>();
        
        page.WaitForAssertion(() => page.Markup.Should().Contain("Unable to communicate with the server. Please try again."));

        var tryAgainButton = page.FindAll("button")
            .Single(button => button.TextContent.Contains("Try again"));
        tryAgainButton.Click();
        
        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
            page.Find("tbody").TextContent.Should().Contain("Sydney");
            
            page.Markup.Should().NotContain("Unable to connect to the server. Please try again.");
        });
        
        await apiClient.Received(2).GetAllAsync();
    }

    [Fact]
    public async Task WhenLoadingCompanies_DisplaysLoadingIndicator()
    {
        await using var context = CreateContext();
        
        var pendingRequest = new TaskCompletionSource<IReadOnlyList<CompanyResponse>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        
        var apiClient = Substitute.For<ICompanyApiClient>();

        apiClient.GetAllAsync().Returns(pendingRequest.Task);
        
        context.Services.AddSingleton(apiClient);
        
        var page = context.Render<Web.Components.Pages.Companies.Companies>();
        
        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-progress-linear").Should().NotBeNull();
            page.Markup.Should().NotContain("There are no companies yet.");
        });
        
        pendingRequest.SetResult([]);
        
        page.WaitForAssertion(() =>
        {
            page.FindAll(".mud-progress-linear").Should().BeEmpty();
            page.Markup.Should().Contain("There are no companies yet.");
        });
    }

    [Fact]
    public async Task WhenAddCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = CreateContext();

        var company = CompanyTestData.CreateCompanyResponse();

        var otherCompany = CompanyTestData.CreateCompanyResponse() with { Name = "Nike", WebsiteUrl = "https://nike.com", Location = "Perth" };

        var apiClient = Substitute.For<ICompanyApiClient>();
        
        apiClient.GetAllAsync().Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company, otherCompany])
        );
        
        context.Services.AddSingleton(apiClient);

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
        await apiClient.Received(2).GetAllAsync();
    }

    [Fact]
    public async Task WhenAddCompanyDialogIsCancelled_DoesNotRefreshCompanies()
    {
        await using var context = CreateContext();

        var company = CompanyTestData.CreateCompanyResponse();

        var apiClient = Substitute.For<ICompanyApiClient>();
        
        apiClient.GetAllAsync().Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company])
        );
        
        context.Services.AddSingleton(apiClient);
        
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
        
        await apiClient.Received(1).GetAllAsync();
        
        var rows =  page.FindAll("tbody tr");
        
        rows.Should().ContainSingle();
        rows[0].TextContent.Should().Contain("Lego");
    }

    [Fact]
    public async Task WhenEditCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = CreateContext();

        var original = CompanyTestData.CreateCompanyResponse();

        var updated = original with { Name = "Lego Australia" };

        var apiClient = Substitute.For<ICompanyApiClient>();

        apiClient.GetAllAsync().Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([original]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([updated]));

        context.Services.AddSingleton(apiClient);

        var dialogReference = Substitute.For<IDialogReference>();

        dialogReference.Result.Returns(
            Task.FromResult<DialogResult?>(DialogResult.Ok(true)));

        var dialogService = Substitute.For<IDialogService>();

        dialogService.ShowAsync<AddEditCompanyDialog>(
                "Edit Company",
                Arg.Any<DialogParameters<AddEditCompanyDialog>>())
            .Returns(Task.FromResult(dialogReference));

        context.Services.AddSingleton(dialogService);

        var page = context.Render<Web.Components.Pages.Companies.Companies>();

        page.WaitForAssertion(() =>
            page.Find("tbody").TextContent.Should().Contain("Lego"));

        var editButton = page.FindAll("button").Single(b => b.TextContent.Trim() == "Edit");
        editButton.Click();
        
        page.WaitForAssertion(() =>
        {
            var grid = page.Find<Web.Components.Pages.Companies.Companies>("tbody").TextContent;
            grid.Should().Contain("Lego Australia");
            grid.Should().NotContain("Lego</td>");
        });
        
        await apiClient.Received(2).GetAllAsync();
    }

    [Fact]
    public async Task WhenDeleteCompanyDialogSucceeds_RefreshesCompanies()
    {
        await using var context = CreateContext();

        var company = CompanyTestData.CreateCompanyResponse();
        
        var apiClient = Substitute.For<ICompanyApiClient>();

        apiClient.GetAllAsync().Returns(
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([company]),
            _ => Task.FromResult<IReadOnlyList<CompanyResponse>>([])
        );
        
        context.Services.AddSingleton(apiClient);
        
        var dialogReference = Substitute.For<IDialogReference>();
        dialogReference.Result.Returns(Task.FromResult<DialogResult?>(DialogResult.Ok(true)));
        
        var dialogService = Substitute.For<IDialogService>();
        dialogService.ShowAsync<DeleteCompanyDialog>("Delete Company", Arg.Any<DialogParameters<DeleteCompanyDialog>>())
            .Returns(Task.FromResult(dialogReference));
        context.Services.AddSingleton(dialogService);
        
        var page = context.Render<Web.Components.Pages.Companies.Companies>();
        
        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().Contain("Lego");
        });
        
        var button = page.FindAll("button").Single(b => b.TextContent.Trim() == "Delete");
        button.Click();
        
        await apiClient.Received(2).GetAllAsync();
        
        page.WaitForAssertion(() =>
        {
            page.Find("tbody").TextContent.Should().NotContain("Lego");
            page.Find("tbody").TextContent.Should().Contain("There are no companies yet.");
        });
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();

        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddMudServices();
        context.AddAuthorization().SetAuthorized("Test User");
        return context;
    }
}