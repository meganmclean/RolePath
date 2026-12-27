using System.Globalization;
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
    private Guid? _busyId;
    private Guid? _loadedFor;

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

    private IEnumerable<FollowUpResponse> Pending =>
        _followUps.Where(followUp => followUp.CompletedAtUtc is null);

    private IEnumerable<FollowUpResponse> Completed =>
        _followUps.Where(followUp => followUp.CompletedAtUtc is not null);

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

    private async Task DeleteAsync(FollowUpResponse followUp)
    {
        var dueDate = followUp.DueOn.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var result = await DialogService.ShowMessageBoxAsync(
            title: "Delete follow-up?",
            message: $"Are you sure you want to delete the {followUp.Title} follow-up? This can't be undone.",
            yesText: "Delete",
            cancelText: "Cancel");

        if (result == true)
            await DeleteFollowUpAsync(followUp.Id);
    }

    private async Task DeleteFollowUpAsync(Guid followUpId)
    {
        _busyId = followUpId;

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
            _busyId = null;
        }
    }

    private Task CompleteAsync(Guid followUpId) =>
        ChangeCompletionAsync(
            followUpId,
            () => ApiClient.CompleteAsync(ApplicationId, followUpId),
            successMessage: "Follow-up completed",
            errorMessage: CompleteError);

    private Task ReopenAsync(Guid followUpId) =>
        ChangeCompletionAsync(
            followUpId,
            () => ApiClient.ReopenAsync(ApplicationId, followUpId),
            successMessage: "Follow-up reopened",
            errorMessage: ReopenError);

    // Complete and reopen return the updated follow-up, and its position can't change
    // (the order is by due date), so it's replaced in place rather than reloaded (5.3 D3).
    private async Task ChangeCompletionAsync(
        Guid followUpId,
        Func<Task<FollowUpResponse>> call,
        string successMessage,
        string errorMessage)
    {
        _busyId = followUpId;

        try
        {
            var result = await ApiCallRunner.RunAsync(call, errorMessage);

            if (result is { Succeeded: true, Value: { } updated })
            {
                ReplaceFollowUp(updated);
                Snackbar.Add(successMessage, Severity.Success);
                return;
            }

            Snackbar.Add(result.ErrorMessage ?? errorMessage, Severity.Error);

            if (result.ErrorCode == ApiErrorCodes.FollowUpNotFound)
                await LoadAsync();
        }
        finally
        {
            _busyId = null;
        }
    }

    private void ReplaceFollowUp(FollowUpResponse updated)
    {
        _followUps = _followUps
            .Select(followUp => followUp.Id == updated.Id ? updated : followUp)
            .ToList();
    }
}