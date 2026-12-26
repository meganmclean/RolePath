using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.FollowUps.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.FollowUps;
using RolePath.Web.Components.Shared;
using RolePath.Web.Enums;

namespace RolePath.Web.Components.FollowUps;

public partial class FollowUpList : ComponentBase
{
    private const string LoadError = "Failed to fetch follow-ups. Please try again.";
    private const string DeleteError = "Failed to delete follow-up. Please try again.";
    private const string CompleteError = "Failed to complete follow-up. Please try again.";
    private const string ReopenError = "Failed to reopen follow-up. Please try again.";

    private IReadOnlyList<FollowUpResponse> _followUps = [];
    private string _errorMessage = string.Empty;
    private PageState _state = PageState.Loading;
    private Guid? _deletingId;
    private Guid _loadedFor;

    [Inject]
    private IFollowUpApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Parameter, EditorRequired]
    public Guid ApplicationId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedFor == ApplicationId)
            return;

        _loadedFor = ApplicationId;

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _state = PageState.Loading;
        _errorMessage = string.Empty;

        var result = await ApiCallRunner.RunAsync(() => ApiClient.GetForApplicationAsync(ApplicationId), LoadError);

        if (!result.Succeeded)
        {
            _state = PageState.Error;
            _errorMessage = result.ErrorMessage ?? LoadError;
            return;
        }

        _state = PageState.Loaded;
        _followUps = result.Value ?? [];
    }

    private async Task AddAsync()
    {
        var parameters = new DialogParameters<AddEditFollowUpDialog>
        {
            { x => x.ApplicationId, ApplicationId }
        };

        if (await DialogService.ShowAndWaitAsync("Add follow-up", parameters))
            await LoadAsync();
    }

    private async Task EditAsync(FollowUpResponse followUp)
    {
        var parameters = new DialogParameters<AddEditFollowUpDialog>
        {
            { x => x.ApplicationId, ApplicationId },
            { x => x.FollowUp, followUp }
        };

        if (await DialogService.ShowAndWaitAsync("Edit follow-up", parameters))
            await LoadAsync();
    }

    private async Task DeleteAsync(Guid followUpId)
    {
        _deletingId = followUpId;

        try
        {
            var result = await ApiCallRunner.RunAsync(() => ApiClient.DeleteAsync(ApplicationId, followUpId),
                DeleteError);

            if (result.Succeeded)
            {
                Snackbar.Add("Follow-up deleted", Severity.Success);
                await LoadAsync();
            }
            else
            {
                Snackbar.Add(result.ErrorMessage ?? DeleteError, Severity.Error);
                if (result.ErrorCode == ApiErrorCodes.FollowUpNotFound)
                    await LoadAsync();
            }
        }
        finally
        {
            _deletingId = null;
        }
    }

    private async Task CompleteAsync(Guid followUpId)
    {
        var result =
            await ApiCallRunner.RunAsync(() => ApiClient.CompleteAsync(ApplicationId, followUpId), CompleteError);

        if (result.Succeeded)
        {
            Snackbar.Add("Completed follow-up", Severity.Success);
            await LoadAsync();
            return;
        }

        Snackbar.Add(result.ErrorMessage ?? CompleteError, Severity.Error);
        if (result.ErrorCode == ApiErrorCodes.FollowUpNotFound)
            await LoadAsync();
    }

    private async Task ReopenAsync(Guid followUpId)
    {
        var result = await ApiCallRunner.RunAsync(() => ApiClient.ReopenAsync(ApplicationId, followUpId), ReopenError);

        if (result.Succeeded)
        {
            Snackbar.Add("Reopened follow-up", Severity.Success);
            await LoadAsync();
            return;
        }

        Snackbar.Add(result.ErrorMessage ?? ReopenError, Severity.Error);
        if (result.ErrorCode == ApiErrorCodes.FollowUpNotFound)
            await LoadAsync();
    }
}