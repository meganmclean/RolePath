using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;
using RolePath.Web.Components.Shared;
using RolePath.Web.Enums;
using static RolePath.Web.Formatting.EnumDisplay;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class JobApplicationDetails : ComponentBase
{
    private const string DefaultError =
        "An unexpected error occurred while retrieving the Job Application. Please try again.";

    private PageState _state = PageState.Loading;
    private bool _isChangingStatus;

    private JobApplicationResponse? Application { get; set; }

    private string? ErrorMessage { get; set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        await GetApplicationAsync();
    }

    private async Task GetApplicationAsync()
    {
        ErrorMessage = null;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.GetByIdAsync(Id),
            DefaultError);

        if (result.ErrorCode == ApiErrorCodes.JobApplicationNotFound)
        {
            NavigationManager.NotFound();
            return;
        }

        if (!result.Succeeded)
        {
            ErrorMessage = result.ErrorMessage;
            _state = PageState.Error;
            return;
        }

        Application = result.Value;
        _state = PageState.Loaded;
    }

    private async Task RestoreAsync()
    {
        const string errorMessage = "Failed to restore application. Please try again.";

        if (Application is null || !Application.IsArchived)
            return;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.RestoreAsync(Id),
            errorMessage);

        if (!result.Succeeded)
        {
            Snackbar.Add(result.ErrorMessage ?? errorMessage, Severity.Error);
            return;
        }

        Application = result.Value;
        Snackbar.Add("Application restored", Severity.Success);
    }

    private async Task ArchiveAsync()
    {
        const string errorMessage = "Failed to archive application. Please try again.";

        if (Application is null || Application.IsArchived)
            return;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.ArchiveAsync(Id),
            errorMessage);

        if (!result.Succeeded)
        {
            Snackbar.Add(result.ErrorMessage ?? errorMessage, Severity.Error);
            return;
        }

        Application = result.Value;
        Snackbar.Add("Application archived", Severity.Success);
    }

    private async Task ChangeStatusAsync(ApplicationStatus status)
    {
        var errorMessage = $"Failed to change status to '{Humanise(status)}'. Please try again.";

        if (Application is null || Application.IsArchived)
            return;

        var parameters = new DialogParameters<ChangeStatusDialog>
        {
            { x => x.TargetStatus, status },
            { x => x.CurrentAppliedOn, Application.AppliedOn }
        };

        var input =
            await DialogService.ShowForResultAsync<ChangeStatusDialog, ChangeStatusDialogResult>(
                "Change status",
                parameters);

        if (input is null)
            return;

        _isChangingStatus = true;

        try
        {
            var command =
                new ChangeJobApplicationStatusCommand(status, Application.Version, input.AppliedOn, input.Note);

            var result = await ApiCallRunner.RunAsync(
                () => ApiClient.ChangeStatusAsync(Id, command),
                errorMessage);

            if (result.Succeeded)
            {
                Application = result.Value;
                Snackbar.Add("Application status updated successfully", Severity.Success);
                return;
            }

            Snackbar.Add(result.ErrorMessage ?? errorMessage, Severity.Error);

            if (result.ErrorCode == ApiErrorCodes.InvalidStatusTransition)
                await GetApplicationAsync();
        }
        finally
        {
            _isChangingStatus = false;
        }
    }

    private async Task OpenEditDialogAsync()
    {
        var parameters = new DialogParameters<AddEditJobApplicationDialog>
        {
            { x => x.Application, Application }
        };

        if (await DialogService.ShowAndWaitAsync("Edit application", parameters))
            await GetApplicationAsync();
    }

    private async Task OpenDeleteDialogAsync()
    {
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, Application!.Id }
        };

        if (await DialogService.ShowAndWaitAsync("Delete application", parameters))
            await GetApplicationAsync();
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

    private async Task ReloadFromErrorStateAsync()
    {
        _state = PageState.Loading;
        await GetApplicationAsync();
    }
}