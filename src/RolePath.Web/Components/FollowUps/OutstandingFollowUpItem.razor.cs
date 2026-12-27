using Microsoft.AspNetCore.Components;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.Components.FollowUps;

public partial class OutstandingFollowUpItem : ComponentBase
{
    [Parameter, EditorRequired]
    public OutstandingFollowUpResponse FollowUp { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<OutstandingFollowUpResponse> OnComplete { get; set; }

    private Task CompleteAsync() => OnComplete.InvokeAsync(FollowUp);
}