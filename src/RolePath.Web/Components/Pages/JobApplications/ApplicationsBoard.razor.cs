using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Enums;
using static RolePath.Web.Formatting.EnumDisplay;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class ApplicationsBoard : ComponentBase
{
    private const string LoadError = "Failed to load job applications board. Please try again.";

    private PageState _state = PageState.Loading;
    private string? _errorMessage;
    private readonly List<BoardCardResponse> _cards = [];
    private MudDropContainer<BoardCardResponse>? _container;
    private readonly HashSet<Guid> _moving = [];

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _state = PageState.Loading;
        _errorMessage = null;

        var result = await ApiCallRunner.RunAsync(() => ApiClient.GetBoardAsync(), LoadError);

        if (!result.Succeeded)
        {
            _state = PageState.Error;
            _errorMessage = result.ErrorMessage ?? LoadError;
            return;
        }

        _state = PageState.Loaded;
        _cards.Clear();
        _cards.AddRange(result.Value!);

        _container?.Refresh();
    }

    private async Task ReloadFromErrorStateAsync() => await LoadAsync();

    private int CountIn(ApplicationStatus status) => _cards.Count(c => c.Status == status);

    private void ReplaceCard(BoardCardResponse replacement)
    {
        var index = _cards.FindIndex(c => c.Id == replacement.Id);
        if (index < 0)
            return;

        _cards[index] = replacement;
        _container?.Refresh();
    }

    private Task MoveAsync(BoardCardResponse card, ApplicationStatus target)
    {
        if (target == card.Status || _moving.Contains(card.Id))
            return Task.CompletedTask;

        ReplaceCard(card with { Status = target });

        return Task.CompletedTask;
    }

    private bool CanDrop(BoardCardResponse card, string zone)
    {
        var target = Enum.Parse<ApplicationStatus>(zone);

        return target == card.Status || card.AllowedNextStatuses.Contains(target);
    }

    private Task OnItemDroppedAsync(MudItemDropInfo<BoardCardResponse> info) =>
        MoveAsync(info.Item!, Enum.Parse<ApplicationStatus>(info.DropzoneIdentifier));
}