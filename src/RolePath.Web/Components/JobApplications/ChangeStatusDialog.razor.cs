using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common.Time;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.Web.Components.JobApplications;

public partial class ChangeStatusDialog : ComponentBase
{
    private DateOnly? _previousDate;
    private string _note;
    private DateTime? _appliedOn;
    public string? _errorMessage { get; set; }
    public bool _isSaving { get; set; }
    
    [Inject]
    private IUserClock Clock { get; set; } = default!;
    
    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Parameter, EditorRequired]
    public ApplicationStatus TargetStatus { get; set; }

    [Parameter]
    public DateOnly? CurrentAppliedOn { get; set; }

    private bool ShowAppliedOn => JobApplicationDateRules.RequiresAppliedOn(TargetStatus);

    protected override void OnInitialized()
    {
        if(ShowAppliedOn)
            _appliedOn = Clock.Today.ToDateTime(TimeOnly.MinValue);
    }

    private void ConfirmAsync()
    {
        var appliedOn = ShowAppliedOn && _appliedOn is { } date
            ? DateOnly.FromDateTime(date)
            : (DateOnly?)null;
        
        var note = string.IsNullOrWhiteSpace(_note) ? null : _note.Trim();
        
        Dialog.Close(DialogResult.Ok(new ChangeStatusDialogResult(note, appliedOn)));
    }
    
    private void CancelAsync() => Dialog.Cancel();
    

    
}