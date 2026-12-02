using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class JobApplicationDetails : ComponentBase
{
    private const string DefaultError =
        "An unexpected error occurred while retrieving the Job Application. Please try again.";

    private JobApplicationResponse? Application { get; set; }

    private string? ErrorMessage { get; set; }

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await GetApplicationAsync();
    }

    private async Task GetApplicationAsync()
    {
        ErrorMessage = string.Empty;
        Application = null;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.GetByIdAsync(Id),
            DefaultError,
            MapApiError);

        if (!result.Succeeded)
        {
            ErrorMessage = result.ErrorMessage ?? DefaultError;
            return;
        }

        Application = result.Value;
        StateHasChanged();
    }

    private async Task RestoreAsync()
    {
        if (!Application!.IsArchived)
            return;

        await ApiCallRunner.RunAsync(() => ApiClient.RestoreAsync(Id),
            "Failed to restore application. Please try again.", MapApiError);

        await ApiClient.RestoreAsync(Id);
        await GetApplicationAsync();
    }

    private async Task ArchiveAsync()
    {
        if (Application!.IsArchived)
            return;

        await ApiCallRunner.RunAsync(() => ApiClient.RestoreAsync(Id),
            "Failed to archive application. Please try again.", MapApiError);
        await GetApplicationAsync();
    }

    private async Task OpenEditDialogAsync()
    {
        var parameters = new DialogParameters<AddEditJobApplicationsDialog>
        {
            { x => x.Application, Application }
        };

        if (await DialogService.ShowAndWaitAsync("Edit Application", parameters))
            await GetApplicationAsync();
    }

    private async Task OpenDeleteDialogAsync()
    {
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, Application!.Id }
        };

        if (await DialogService.ShowAndWaitAsync("Delete Application", parameters))
            await GetApplicationAsync();
    }

    private string? MapApiError(ApiException ex)
    {
        return ex switch
        {
            { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.JobApplicationNotFound }
                => "This job application no longer exists.",
            _ => null
        };
    }

    private static string FormatSalary(JobApplicationResponse application)
    {
        var currency = application.SalaryCurrency ?? "";
        var range = (application.SalaryMin, application.SalaryMax) switch
        {
            ({ } min, { } max) => $"{min:N0} – {max:N0}",
            ({ } min, null) => $"From {min:N0}",
            (null, { } max) => $"Up to {max:N0}",
            _ => ""
        };

        return $"{currency} {range} {application.SalaryPeriod}".Trim();
    }
}