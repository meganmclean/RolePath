using FluentValidation;
using Microsoft.AspNetCore.Components;
using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;
using RolePath.Web.ApiClients.FollowUps;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.FollowUps;

public partial class AddEditFollowUpDialog : FormDialogBase
{
    private FollowUpFormModel _model = default!;
    private FollowUpFormModel _originalModel = default!;

    [Inject]
    private IFollowUpApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IValidator<CreateFollowUpCommand> CreateValidator { get; set; } = default!;

    [Inject]
    private IValidator<UpdateFollowUpCommand> UpdateValidator { get; set; } = default!;

    [Parameter, EditorRequired]
    public Guid ApplicationId { get; set; }

    [Parameter]
    public FollowUpResponse? FollowUp { get; set; }

    private bool IsEditMode => FollowUp is not null;

    private bool HasUnsavedChanges => _model != _originalModel;

    private DateOnly DueOnDate => _model.DueOn is { } dueOn ? DateOnly.FromDateTime(dateTime: dueOn) : default;

    private Func<object, string, Task<IEnumerable<string>>> FieldValidation => ValidateFieldAsync;

    protected override void OnInitialized()
    {
        _model = FollowUp is not null
            ? From(response: FollowUp)
            : new FollowUpFormModel();

        _originalModel = _model with { };
    }

    private Task SaveAsync()
    {
        return SubmitAsync(() => FollowUp is { } followUp
            ? ApiClient.UpdateAsync(ApplicationId, followUp.Id, ToUpdateCommand())
            : ApiClient.CreateAsync(ApplicationId, ToCreateCommand()));
    }

    private async Task CancelAsync()
    {
        if (!HasUnsavedChanges)
        {
            MudDialog.Cancel();
            return;
        }

        var discard = await DialogService.ShowMessageBoxAsync(
            title: "Discard unsaved changes?",
            message: "You have unsaved changes. If you close the dialog, your changes will be lost.",
            yesText: "Discard changes",
            cancelText: "Cancel");

        if (discard == true)
            MudDialog.Cancel();
    }

    private Task<IEnumerable<string>> ValidateFieldAsync(object model, string propertyName)
    {
        return IsEditMode
            ? ValidatePropertyAsync(UpdateValidator, ToUpdateCommand(), propertyName)
            : ValidatePropertyAsync(CreateValidator, ToCreateCommand(), propertyName);
    }

    private static FollowUpFormModel From(FollowUpResponse response)
    {
        return new FollowUpFormModel
        {
            Title = response.Title,
            Description = response.Description,
            DueOn = response.DueOn.ToDateTime(time: TimeOnly.MinValue)
        };
    }

    private CreateFollowUpCommand ToCreateCommand()
    {
        return new CreateFollowUpCommand(
            Title: _model.Title!,
            Description: _model.Description,
            DueOn: DueOnDate
        );
    }

    private UpdateFollowUpCommand ToUpdateCommand()
    {
        return new UpdateFollowUpCommand(
            Title: _model.Title!,
            Description: _model.Description,
            DueOn: DueOnDate
        );
    }

    private record FollowUpFormModel
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public DateTime? DueOn { get; set; }
    }
}