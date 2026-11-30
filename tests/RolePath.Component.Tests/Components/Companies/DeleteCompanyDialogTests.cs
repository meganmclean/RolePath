using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Bunit;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestInfrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Companies;
using Xunit;

namespace RolePath.Component.Tests.Components;

public class DeleteCompanyDialogTests
{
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

    [Theory]
    [InlineData(HttpStatusCode.Conflict, "company_has_applications", "This company cannot be deleted because it has associated job applications.")]
    [InlineData(HttpStatusCode.NotFound, null, "This company no longer exists.")]
    [InlineData(HttpStatusCode.Unauthorized, null, "Your session is no longer valid. Please sign in again.")]
    public async Task WhenApiReturnsError_DisplaysAppropriateMessage(HttpStatusCode statusCode, string? errorCode, string expectedMessage)
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var company = CompanyTestData.CreateResponse();
        
        context.ApiClient.DeleteAsync(company.Id).ThrowsAsync(new ApiException(statusCode, "Error", code: errorCode));
        
        var provider = context.Render<MudDialogProvider>();
        
        var dialogReference = await OpenDialogAsync(provider, dialogService, company.Id, company.Name);
        
        var deleteButton = provider.FindAll(".mud-dialog-actions button").Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(expectedMessage);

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
            provider.Find(".mud-alert").TextContent.Should().Contain("Unable to connect to the server. Please try again.");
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