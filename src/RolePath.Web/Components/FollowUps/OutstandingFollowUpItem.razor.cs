using Microsoft.AspNetCore.Components;
using RolePath.Application.Common.Time;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.Components.FollowUps;

public partial class OutstandingFollowUpItem : ComponentBase
{
    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public OutstandingFollowUpResponse FollowUp { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<OutstandingFollowUpResponse> OnComplete { get; set; }

    private int DaysOverdue =>
        Clock.Today.DayNumber - FollowUp.DueOn.DayNumber;

    private Task CompleteAsync() => OnComplete.InvokeAsync(FollowUp);


}