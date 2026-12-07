using System;
using System.Linq;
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
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.JobApplications;

public class DeleteJobApplicationsDialogTests
{
    [Fact]
    public async Task Delete_WhenApiFails_StaysOpenAndShowsMessage()
    {
        await using var context = new ComponentTestContext();
        
        var application = JobApplicationResponses.Create();

        context.JobApplicationApiClient
            .DeleteAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var provider = context.Render<MudDialogProvider>();
        
        var dialogReference = await OpenDialogAsync(provider, application.Id);

        provider.WaitForElement(".mud-dialog");

        var deleteButton = provider.DialogButton("Delete");
        
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ConnectionFailed);
            
            dialogReference.Result.IsCompleted.Should().BeFalse("the dialog stays open so the user can retry");
        });
        
        await context.JobApplicationApiClient.Received(1).DeleteAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_WhenSucceeds_ClosesWithOk()
    {
        await using var  context = new ComponentTestContext();
        
        var application = JobApplicationResponses.Create();

        context.JobApplicationApiClient.DeleteAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        
        var provider = context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, application.Id },
        };

        var dialogReference = await OpenDialogAsync(provider, application.Id);
        
        provider.WaitForElement(".mud-dialog");

        var deleteButton = provider.DialogButton("Delete");
        
        await deleteButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            dialogReference.Result.IsCompletedSuccessfully.Should().BeTrue();
        });
    }
    
    private static Task<IDialogReference> OpenDialogAsync(
        IRenderedComponent<MudDialogProvider> provider, Guid applicationId)
        => provider.OpenDialogAsync("Delete Job Application",
            new DialogParameters<DeleteJobApplicationDialog>
            {
                { x => x.ApplicationId, applicationId}
            });
}