using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.JobApplications;

public class DeleteJobApplicationsDialogTests
{
    [Fact]
    public async Task Delete_WhenApiFails_StaysOpenAndShowsMessage()
    {
        await using var context = new JobApplicationDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var application = ApplicationTestData.CreateResponse();

        context.ApplicationApiClient
            .DeleteAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var provider = context.Render<MudDialogProvider>();
        
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            {x => x.ApplicationId, application.Id},
        };
        
        var dialogReference = await provider.InvokeAsync(
            () => dialogService.ShowAsync<DeleteJobApplicationDialog>("Delete Application", parameters));

        provider.WaitForElement(".mud-dialog");

        var deleteButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ConnectionFailed);
            
            dialogReference.Result.IsCompleted.Should().BeFalse("the dialog stays open so the user can retry");
        });
        
        await context.ApplicationApiClient.Received(1).DeleteAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_WhenSucceeds_ClosesWithOk()
    {
        await using var  context = new JobApplicationDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();
        
        var application = ApplicationTestData.CreateResponse();

        context.ApplicationApiClient.DeleteAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        
        var provider = context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, application.Id },
        };

        var dialogReference = await provider.InvokeAsync(() =>
            dialogService.ShowAsync<DeleteJobApplicationDialog>("Delete Application", parameters));
        
        provider.WaitForElement(".mud-dialog");

        var deleteButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Delete");
        
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            dialogReference.Result.IsCompletedSuccessfully.Should().BeTrue();
        });
    }
}