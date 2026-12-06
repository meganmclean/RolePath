using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Application.Companies.Queries;
using RolePath.Application.JobApplications.Commands;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.JobApplications;

public class AddEditJobApplicationDialogTests
{
    [Fact]
    public async Task Save_WhenConcurrencyConflict_ShowsCatalogMessage()
    {
        await using var context = new ComponentTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();
        var application = ApplicationTestData.CreateResponse() with { CompanyId = company.Id };

        context.CompanyApiClient.GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>())
            .Returns([company]);

        context.ApplicationApiClient
            .UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.ConcurrencyConflict, null, null));

        var provider = context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<AddEditJobApplicationsDialog>()
        {
            { x => x.Application, application },
        };

        var dialogReference = await provider.InvokeAsync(() =>
            dialogService.ShowAsync<AddEditJobApplicationsDialog>("Edit application", parameters));

        provider.WaitForElement(".mud-dialog");

        var jobTitle = provider.FindComponents<MudTextField<string>>().Single(f => f.Instance.Label == "Job title");

        await provider.InvokeAsync(() => jobTitle.Instance.ValueChanged.InvokeAsync("Senior Developer"));

        var saveButton = provider.FindAll<MudDialogProvider>(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");

        await saveButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain(ApiErrorMessages.ForCode(ApiErrorCodes.ConcurrencyConflict));

            dialogReference.Result.IsCompleted.Should().BeFalse("the user should be able to reload and retry");
        });

        await context.ApplicationApiClient.Received(1).UpdateAsync(application.Id,
            Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_WhenSelectedCompanyNoLongerExists_ShowsContextualMessage()
    {
        await using var context = new ComponentTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var application = ApplicationTestData.CreateResponse();

        context.ApplicationApiClient
            .UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.NotFound, ApiErrorCodes.CompanyNotFound,
                ApiErrorCodes.CompanyNotFound, null));
        
        var provider = context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<AddEditJobApplicationsDialog>()
        {
            { x => x.Application, application },
        };

        _ = provider.InvokeAsync(() =>
            dialogService.ShowAsync<AddEditJobApplicationsDialog>("Edit application", parameters));
        
        provider.WaitForElement(".mud-dialog");
        
        var jobTitle = provider.FindComponents<MudTextField<string>>().Single(f => f.Instance.Label == "Job title");

        await provider.InvokeAsync(() => jobTitle.Instance.ValueChanged.InvokeAsync("Senior Developer"));
        
        var saveButton = provider.FindAll<MudDialogProvider>(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");
        
        await saveButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain("The selected company no longer exists. Choose another company and try again.");
        });
        
        await context.ApplicationApiClient.Received(1).UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenLoading_ShowsProgressThenDetails()
    {
        await using var context = new ComponentTestContext();

        
        
    }
}