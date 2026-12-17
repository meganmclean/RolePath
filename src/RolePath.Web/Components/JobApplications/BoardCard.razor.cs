using Microsoft.AspNetCore.Components;
using RolePath.Application.Common.Time;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.Formatting;

namespace RolePath.Web.Components.JobApplications;

public partial class BoardCard : ComponentBase
{
    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public BoardCardResponse Card { get; set; } = default!;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<ApplicationStatus> OnMoveRequested { get; set; }

    private RelevantDate RelevantDate => Clock.GetRelevantDate(Card);
    
    private async Task OnStatusSelected(ApplicationStatus status) => await OnMoveRequested.InvokeAsync(status);
}