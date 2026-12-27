using System.Globalization;
using Microsoft.AspNetCore.Components;
using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Formatting;

namespace RolePath.Web.Components.JobApplications;

public partial class StatusTimeline : ComponentBase
{
    private const string LoadFailedMessage = "Couldn't load the status history. Please try again.";

    private IReadOnlyList<StatusHistoryEntryResponse>? _history;
    private string? _errorMessage;
    private (Guid Id, Guid Version)? _loadedFor;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public Guid ApplicationId { get; set; }

    [Parameter, EditorRequired]
    public Guid Version { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedFor == (ApplicationId, Version))
            return;

        _loadedFor = (ApplicationId, Version);

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var requestedFor = _loadedFor;
        _errorMessage = null;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.GetStatusHistoryAsync(ApplicationId),
            LoadFailedMessage);

        // If a newer request arrived while request was in flight,
        // its own load will update the view
        if (requestedFor != _loadedFor)
            return;

        if (!result.Succeeded)
        {
            _errorMessage = result.ErrorMessage ?? LoadFailedMessage;
            return;
        }

        _history = result.Value;
    }

    private static string Describe(StatusHistoryEntryResponse entry) =>
        entry.FromStatus is { } from
            ? $"{EnumDisplay.Humanise(from)} → {EnumDisplay.Humanise(entry.ToStatus)}"
            : "Created";

    private string FormatTime(DateTime changedAtUtc) => Clock.ToUserTime(changedAtUtc)
        .ToString("dd MMM yyyy h:mm tt", CultureInfo.InvariantCulture);
}