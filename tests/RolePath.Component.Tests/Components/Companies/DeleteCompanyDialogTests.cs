using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestInfrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Companies;
using Xunit.Abstractions;

namespace RolePath.Component.Tests.Components.Companies;

public class DeleteCompanyDialogTests
{
    private readonly ITestOutputHelper _output;

    public DeleteCompanyDialogTests(ITestOutputHelper output)
    {
        _output = output;
    }


    [Fact]
    public async Task WhenOpened_DisplaysCompanyName()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();

        var provider = context.Render<MudDialogProvider>();

        await OpenDialogAsync(provider, dialogService, company.Id, company.Name);
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-dialog-title").TextContent.Should().Contain("Delete Company");
            
            provider.Find(".mud-dialog-content").TextContent.Should().Contain($"Are you sure you want to delete {company.Name}?");
            
            var buttons = provider.FindAll(".mud-dialog-actions button");

            buttons.Should().Contain(b => b.TextContent.Trim() == "Cancel");
            buttons.Should().Contain(b => b.TextContent.Trim() == "Delete");
        });
    }

    [Fact]
    public async Task WhenDeleteSucceeds_ClosesDialogWithSuccess()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var company = CompanyTestData.CreateResponse();
        
        context.ApiClient.DeleteAsync(company.Id).Returns(Task.CompletedTask);
        
        var provider = context.Render<MudDialogProvider>();
        
        var dialogReference = await OpenDialogAsync(provider,  dialogService, company.Id, company.Name);

        var deleteButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();
        
        await context.ApiClient.Received(1).DeleteAsync(company.Id);

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeFalse();
        result.Data.Should().Be(true);
    }

    public static TheoryData<HttpStatusCode, string?, string> DeleteErrors => new()
    {
        {
            HttpStatusCode.Conflict,
            ApiErrorCodes.CompanyHasApplications,
            ApiErrorMessages.ForCode(ApiErrorCodes.CompanyHasApplications)!
        },
        {
            HttpStatusCode.NotFound,
            ApiErrorCodes.CompanyNotFound,
            ApiErrorMessages.ForCode(ApiErrorCodes.CompanyNotFound)!
        },
        {
            HttpStatusCode.Unauthorized,
            ApiErrorCodes.Unauthenticated,
            ApiErrorMessages.SessionExpired
        }
    };
    [Theory]
    [MemberData(nameof(DeleteErrors))]
    public async Task WhenApiReturnsError_DisplaysAppropriateMessage(HttpStatusCode statusCode, string? code, string message)
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var company = CompanyTestData.CreateResponse();
        
        context.ApiClient.DeleteAsync(company.Id).ThrowsAsync(new ApiException(statusCode, code, null, null));
        
        var provider = context.Render<MudDialogProvider>();
        
        var dialogReference = await OpenDialogAsync(provider, dialogService, company.Id, company.Name);

        _output.WriteLine((provider.Markup));
        
        var deleteButton = provider.FindAll(".mud-dialog-actions button").Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(message);

            provider.Find(".mud-dialog-content").Should().NotBeNull();
            
            dialogReference.Result.IsCompleted.Should().BeFalse();
        });
        
        await context.ApiClient.Received(1).DeleteAsync(company.Id);
    }

    [Fact]
    public async Task WhenApiFails_DialogStaysOpen()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var company = CompanyTestData.CreateResponse();
        
        context.ApiClient.DeleteAsync(company.Id).ThrowsAsync(new HttpRequestException("Connection refused"));
        
        var provider = context.Render<MudDialogProvider>();

        var dialogReference = await OpenDialogAsync(provider, dialogService, company.Id, company.Name);
        
        var deleteButton = provider.FindAll(".mud-dialog-actions button").Single(b => b.TextContent.Trim() == "Delete");
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ConnectionFailed);
            provider.Find(".mud-dialog-content").Should().NotBeNull();
            
            dialogReference.Result.IsCompleted.Should().BeFalse();
        });
        await context.ApiClient.Received(1).DeleteAsync(company.Id);
    }

    [Fact]
    public async Task WhenCancelled_ClosesWithoutDeleting()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var provider = context.Render<MudDialogProvider>();
        
        var company = CompanyTestData.CreateResponse();
        
        var dialogReference = await OpenDialogAsync(provider, dialogService, company.Id, company.Name);
        
        var cancelButton = provider.FindAll(".mud-dialog-actions button").Single(b => b.TextContent.Trim() == "Cancel");
        
        await cancelButton.ClickAsync();
        
        var result = await dialogReference.Result;
        
        await context.ApiClient.DidNotReceiveWithAnyArgs().DeleteAsync(default);
        
        result.Should().NotBeNull();
        result.Canceled.Should().BeTrue();
    }

    [Fact]
    public async Task WhenCompanyHasApplications_StaysOpenAndShowsMessage()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var company = CompanyTestData.CreateResponse();
        
        context.ApiClient
            .DeleteAsync(company.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.CompanyHasApplications, null, null));
        
        var provider = context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, company.Id },
            { x => x.CompanyName, company.Name }
        };
        
        var dialogReference = await provider.InvokeAsync(() => 
            dialogService.ShowAsync<DeleteCompanyDialog>("Delete Company", parameters));

        provider.WaitForElement(".mud-dialog");
        
        var deleteButton = provider.FindAll<MudDialogProvider>(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain(ApiErrorMessages.ForCode(ApiErrorCodes.CompanyHasApplications));
            
            dialogReference.Result.IsCompleted.Should().BeFalse();
        });
        
        await context.ApiClient.Received(1).DeleteAsync(company.Id, Arg.Any<CancellationToken>());
    }
    
    [Fact]
    public async Task WhenFieldErrorExists_FieldAndBannerErrorMessagesAreShown()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();

        context.ApiClient
            .DeleteAsync(company.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
                new Dictionary<string, string[]>
                {
                    ["Name"] = ["Company name must be between 2 and 150 characters."],
                    ["WebsiteUrl"] = ["Website URL must be a valid absolute HTTP or HTTPS URL."],
                }));

        var provider =  context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, company.Id },
            { x => x.CompanyName, company.Name }
        };
        
        await provider.InvokeAsync(() => dialogService.ShowAsync<DeleteCompanyDialog>("Delete Company", parameters));
        
        provider.WaitForElement(".mud-dialog");
        
        var deleteButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Delete");

        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ValidationFailed);

            provider.Find(".mud-alert").TextContent.Should()
                .Contain("Company name must be between 2 and 150 characters.");
            
            provider.Find(".mud-alert").TextContent.Should()
                .Contain("Website URL must be a valid absolute HTTP or HTTPS URL.");
        });
    }

    private static async Task<IDialogReference> OpenDialogAsync(IRenderedComponent<MudDialogProvider> provider,
        IDialogService dialogService, Guid companyId, string companyName)
    {
        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, companyId },
            { x => x.CompanyName, companyName }
        };
        
        return await provider.InvokeAsync(() => dialogService
            .ShowAsync<DeleteCompanyDialog>("Delete company", parameters));
    }
}