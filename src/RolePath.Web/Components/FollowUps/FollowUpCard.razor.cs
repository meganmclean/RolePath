using System.Globalization;
using Microsoft.AspNetCore.Components;
using RolePath.Application.Common.Time;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.Components.FollowUps;

public partial class FollowUpCard : ComponentBase
{
    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public FollowUpResponse FollowUp { get; set; } = default!;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<FollowUpResponse> OnEdit { get; set; }

    [Parameter]
    public EventCallback<FollowUpResponse> OnDelete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnComplete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnReopen { get; set; }

    private bool IsCompleted => FollowUp.CompletedAtUtc != null;

    private static string FormatDate(DateOnly date) =>
        date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private Task IsCompletedChanged(bool complete)
    {
        if (complete)
            return OnComplete.InvokeAsync(FollowUp.Id);

        return OnReopen.InvokeAsync(FollowUp.Id);
    }

    private Task Edit() => OnEdit.InvokeAsync(FollowUp);

    private Task Delete() => OnDelete.InvokeAsync(FollowUp);
}