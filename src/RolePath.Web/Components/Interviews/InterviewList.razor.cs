using System.Globalization;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Common.Time;
using RolePath.Application.Interviews.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Interviews;
using RolePath.Web.Components.Shared;
using RolePath.Web.Enums;
using RolePath.Web.Formatting;

namespace RolePath.Web.Components.Interviews;

public partial class InterviewList : ComponentBase
{
    private const string LoadError = "Failed to fetch interviews. Please try again.";
    private const string DeleteError = "Failed to delete interview. Please try again.";
    private IReadOnlyList<InterviewResponse> _interviews = [];
    private string? _errorMessage = string.Empty;
    private PageState _state = PageState.Loading;
    private Guid? _deletingId;
    private Guid? _loadedFor;

    [Inject]
    private IInterviewApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IUserClock Clock { get; set; } = default!;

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
        _interviews = result.Value ?? [];
    }

    private async Task AddAsync()
    {
        var parameters = new DialogParameters<AddEditInterviewDialog>
        {
            { x => x.ApplicationId, ApplicationId }
        };

        if (await DialogService.ShowAndWaitAsync("Add interview", parameters))
            await LoadAsync();
    }

    private async Task EditAsync(InterviewResponse interview)
    {
        var parameters = new DialogParameters<AddEditInterviewDialog>
        {
            { x => x.ApplicationId, ApplicationId },
            { x => x.Interview, interview }
        };

        if (await DialogService.ShowAndWaitAsync("Edit interview", parameters))
            await LoadAsync();
    }

    private async Task DeleteAsync(InterviewResponse interview)
    {
        var type = EnumDisplay.Humanise(interview.InterviewType);
        var date = Clock.ToUserDate(interview.ScheduledStartUtc)
            .ToString("d MMM yyyy", CultureInfo.InvariantCulture);

        var result = await DialogService.ShowMessageBoxAsync(
            title: "Delete interview?",
            message: $"Are you sure you want to delete the {type} interview on {date}? This can't be undone.",
            yesText: "Delete",
            cancelText: "Cancel");

        if (result == true)
            await DeleteInterviewAsync(interview.Id);
    }

    private async Task DeleteInterviewAsync(Guid interviewId)
    {
        _deletingId = interviewId;

        try
        {
            var result =
                await ApiCallRunner.RunAsync(() => ApiClient.DeleteAsync(ApplicationId, interviewId),
                    DeleteError);

            if (result.Succeeded)
            {
                Snackbar.Add("Interview deleted", Severity.Success);
                await LoadAsync();
            }
            else
            {
                Snackbar.Add(result.ErrorMessage ?? DeleteError, Severity.Error);

                if (result.ErrorCode == ApiErrorCodes.InterviewNotFound)
                    await LoadAsync();
            }
        }
        finally
        {
            _deletingId = null;
        }
    }
}