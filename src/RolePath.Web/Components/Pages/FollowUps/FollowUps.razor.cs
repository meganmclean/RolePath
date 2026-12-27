using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Common.Time;
using RolePath.Application.FollowUps.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.FollowUps;
using RolePath.Web.Enums;

namespace RolePath.Web.Components.Pages.FollowUps;

public partial class FollowUps : ComponentBase
{
    private const string LoadError = "Failed to load outstanding follow-ups. Please try again.";
    private const string CompleteError = "Failed to mark follow-up complete. Please try again.";

    private PageState _state = PageState.Loading;
    private string _errorMessage = string.Empty;
    private OutstandingFollowUpsResponse? _followUps;
    private Guid? _busyId;


    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IFollowUpApiClient ApiClient { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _state = PageState.Loading;
        _errorMessage = string.Empty;

        var result = await ApiCallRunner.RunAsync(() => ApiClient.GetOutstandingAsync(), LoadError);

        if (!result.Succeeded)
        {
            _state = PageState.Error;
            _errorMessage = result.ErrorMessage ?? LoadError;
            return;
        }

        _state = PageState.Loaded;
        _followUps = result.Value!;
    }

    private async Task CompleteAsync(OutstandingFollowUpResponse followUp)
    {
        _busyId = followUp.Id;

        try
        {
            var result =
                await ApiCallRunner.RunAsync(() => ApiClient.CompleteAsync(followUp.JobApplicationId, followUp.Id),
                    CompleteError);

            if (result.Succeeded)
            {
                _followUps = _followUps! with
                {
                    Overdue = Without(_followUps.Overdue, followUp.Id),
                    DueToday = Without(_followUps.DueToday, followUp.Id),
                    Upcoming = Without(_followUps.Upcoming, followUp.Id)
                };

                Snackbar.Add("Follow-up complete", Severity.Success);
                return;
            }

            Snackbar.Add(result.ErrorMessage ?? CompleteError, Severity.Error);

            if (result.ErrorCode is ApiErrorCodes.FollowUpNotFound or ApiErrorCodes.JobApplicationNotFound)
                await LoadAsync();
        }
        finally
        {
            _busyId = null;
        }
    }

    private static IReadOnlyList<OutstandingFollowUpResponse> Without(
        IReadOnlyList<OutstandingFollowUpResponse> followUps, Guid id) =>
        followUps
            .Where(followUp => followUp.Id != id)
            .ToList();
}