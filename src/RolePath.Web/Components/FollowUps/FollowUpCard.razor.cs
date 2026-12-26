using System.Globalization;
using Microsoft.AspNetCore.Components;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.Components.FollowUps;

public partial class FollowUpCard : ComponentBase
{
    [Parameter, EditorRequired]
    public FollowUpResponse FollowUp { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<FollowUpResponse> OnEdit { get; set; }

    [Parameter]
    public EventCallback<Guid> OnDelete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnComplete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnReopen { get; set; }

    private bool IsCompleted => FollowUp.CompletedAtUtc != null;

    private static string FormatDate(DateOnly? date) =>
        date?.ToString("d MMM yyyy", CultureInfo.InvariantCulture)
        ?? "Not specified";

    private static string FormatDate(DateTime? date) =>
        date?.ToString("d MMM yyyy", CultureInfo.InvariantCulture)
        ?? "Not specified";

    private void IsCompletedChanged(bool complete)
    {
        if (complete)
            OnComplete.InvokeAsync(FollowUp.Id);
        else
            OnReopen.InvokeAsync(FollowUp.Id);
    }

    private void Edit() => OnEdit.InvokeAsync(FollowUp);

    private void Delete() => OnDelete.InvokeAsync(FollowUp.Id);
}