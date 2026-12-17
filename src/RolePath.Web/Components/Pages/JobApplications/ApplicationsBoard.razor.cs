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
    private IReadOnlyList<BoardCardResponse> _cards = new List<BoardCardResponse>();
    private MudDropContainer<BoardCardResponse> _container;
    private readonly HashSet<Guid> _moving = [];

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    protected override async Task OnInitializedAsync() => await LoadAsync();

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
        _cards = result.Value ?? new List<BoardCardResponse>();
    }

    private async Task ReloadFromErrorStateAsync()
    {
        throw new NotImplementedException();
    }

    private bool CanDrop(BoardCardResponse arg1, string arg2)
    {
        throw new NotImplementedException();
    }

    private Task OnItemDroppedAsync()
    {
        throw new NotImplementedException();
    }

    private int CountIn(ApplicationStatus status) => _cards.Count(c => c.Status == status);

    private Task MoveAsync(BoardCardResponse card, ApplicationStatus targetStatus)
    {
        Snackbar.Add($"TODO: move {card.JobTitle} to {Humanise(targetStatus)}");
        return Task.CompletedTask;
    }
}