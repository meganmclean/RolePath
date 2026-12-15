using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common.Time;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.Web.Components.JobApplications;

public partial class ChangeStatusDialog : ComponentBase
{
    private string? _note;
    private DateTime? _appliedOn;
    
    [Inject]
    private IUserClock Clock { get; set; } = default!;
    
    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Parameter, EditorRequired]
    public ApplicationStatus TargetStatus { get; set; }

    [Parameter]
    public DateOnly? CurrentAppliedOn { get; set; }

    private bool ShowAppliedOn => JobApplicationDateRules.RequiresAppliedOn(TargetStatus) && CurrentAppliedOn is null;

    protected override void OnInitialized()
    {
        if(ShowAppliedOn)
            _appliedOn = Clock.Today.ToDateTime(TimeOnly.MinValue);
    }

    private void Confirm()
    {
        var appliedOn = ShowAppliedOn && _appliedOn is { } date
            ? DateOnly.FromDateTime(date)
            : (DateOnly?)null;
        
        var note = string.IsNullOrWhiteSpace(_note) ? null : _note.Trim();
        
        Dialog.Close(DialogResult.Ok(new ChangeStatusDialogResult(note, appliedOn)));
    }
    
    private void Cancel() => Dialog.Cancel();
    

    
}