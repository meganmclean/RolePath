using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;
using RolePath.Web.Components.Shared;
using RolePath.Web.Enums;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class ApplicationsBoard : ComponentBase, IDisposable
{
    private const string LoadError = "Failed to load the applications board. Please try again.";
    private const string MoveError = "Failed to move the application. Please try again.";

    // public so it can be accessed in tests
    // ReSharper disable once MemberCanBePrivate.Global
    public const string ConcurrencyMessage =
        "This application was changed elsewhere, so the board has been refreshed. Try the move again.";

    private readonly CancellationTokenSource _cts = new();

    private PageState _state = PageState.Loading;
    private string? _errorMessage;
    private readonly List<BoardCardResponse> _cards = [];
    private MudDropContainer<BoardCardResponse>? _container;
    private readonly HashSet<Guid> _moving = [];

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        var ct = _cts.Token;
        _errorMessage = null;

        var result = await ApiCallRunner.RunAsync(() => ApiClient.GetBoardAsync(ct), LoadError, ct: ct);

        if (result.Cancelled)
            return;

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

    private async Task ReloadFromErrorStateAsync()
    {
        _state = PageState.Loading;
        await LoadAsync();
    }

    private int CountIn(ApplicationStatus status) => _cards.Count(c => c.Status == status);

    private void ReplaceCardAndSort(BoardCardResponse replacement)
    {
        var index = _cards.FindIndex(c => c.Id == replacement.Id);
        if (index < 0)
            return;

        _cards[index] = replacement;

        _cards.Sort((a, b) =>
        {
            var byUpdated = b.UpdatedAtUtc.CompareTo(a.UpdatedAtUtc);
            return byUpdated != 0 ? byUpdated : a.Id.CompareTo(b.Id);
        });

        _container?.Refresh();
    }

    private async Task MoveAsync(BoardCardResponse card, ApplicationStatus target)
    {
        if (target == card.Status || _moving.Contains(card.Id))
            return;

        var ct = _cts.Token;

        var original = card;
        ReplaceCardAndSort(original with { Status = target });

        var details = await GetMoveDetailsAsync(original, target);

        if (details is null)
        {
            ReplaceCardAndSort(original);
            return;
        }

        SetMoving(original.Id, true);
        StateHasChanged();

        try
        {
            var command =
                new ChangeJobApplicationStatusCommand(target, original.Version, details.AppliedOn, details.Note);

            var result = await ApiCallRunner.RunAsync(() => ApiClient.ChangeStatusAsync(original.Id, command, ct),
                MoveError,
                MapMoveError, ct);

            if (result.Cancelled)
                return;

            if (result.Succeeded)
            {
                ReplaceCardAndSort(ApplyStatusChange(original, result.Value!));
                return;
            }

            ReplaceCardAndSort(original);
            Snackbar.Add(result.ErrorMessage ?? MoveError, Severity.Error);

            if (result.ErrorCode is ApiErrorCodes.ConcurrencyConflict
                or ApiErrorCodes.InvalidStatusTransition
                or ApiErrorCodes.JobApplicationNotFound)
                await LoadAsync();
        }
        finally
        {
            SetMoving(original.Id, false);
        }
    }

    private static BoardCardResponse ApplyStatusChange(BoardCardResponse card, JobApplicationResponse updated)
    {
        return card with
        {
            Status = updated.Status,
            AppliedOn = updated.AppliedOn,
            UpdatedAtUtc = updated.UpdatedAtUtc,
            Version = updated.Version
        };
    }

    private void SetMoving(Guid id, bool isMoving)
    {
        if (isMoving)
            _moving.Add(id);
        else
            _moving.Remove(id);

        _container?.Refresh();
    }

    private async Task<ChangeStatusDialogResult?> GetMoveDetailsAsync(BoardCardResponse card, ApplicationStatus target)
    {
        if (!ApplicationStatusTransitions.IsTerminal(target))
            return new ChangeStatusDialogResult(Note: null, AppliedOn: null);

        var parameters = new DialogParameters<ChangeStatusDialog>
        {
            { x => x.TargetStatus, target },
            { x => x.CurrentAppliedOn, card.AppliedOn }
        };

        return await DialogService.ShowForResultAsync<ChangeStatusDialog, ChangeStatusDialogResult>("Change status",
            parameters);
    }

    private static string? MapMoveError(ApiException error) =>
        error.Code == ApiErrorCodes.ConcurrencyConflict
            ? ConcurrencyMessage
            : null;

    private static bool CanDrop(BoardCardResponse card, string zone)
    {
        var target = Enum.Parse<ApplicationStatus>(zone);

        return target == card.Status || card.AllowedNextStatuses.Contains(target);
    }

    private Task OnItemDroppedAsync(MudItemDropInfo<BoardCardResponse> info) =>
        MoveAsync(info.Item!, Enum.Parse<ApplicationStatus>(info.DropzoneIdentifier));

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}