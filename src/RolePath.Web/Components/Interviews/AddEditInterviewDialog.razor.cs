using FluentValidation;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common.Time;
using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients.Interviews;
using RolePath.Web.Components.Shared;
using RolePath.Web.Formatting;

namespace RolePath.Web.Components.Interviews;

public partial class AddEditInterviewDialog : FormDialogBase
{
    private InterviewFormModel _model = default!;
    private InterviewFormModel _originalModel = new();
    private MudTimePicker? _timePicker;

    [Inject]
    private IInterviewApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IValidator<CreateInterviewCommand> CreateValidator { get; set; } = default!;

    [Inject]
    private IValidator<UpdateInterviewCommand> UpdateValidator { get; set; } = default!;

    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public Guid ApplicationId { get; set; }

    [Parameter]
    public InterviewResponse? Interview { get; set; }

    private bool IsEditMode => Interview is not null;

    private bool HasUnsavedChanges => _model != _originalModel;

    protected override void OnInitialized()
    {
        _model = Interview is not null
            ? From(Interview)
            : new InterviewFormModel();

        _originalModel = _model with { };
    }

    private Task SaveAsync()
    {
        return SubmitAsync(() => Interview is { } interview
            ? ApiClient.UpdateAsync(ApplicationId, interview.Id, ToUpdateCommand())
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
            cancelText: "Keep editing");

        if (discard == true)
            MudDialog.Cancel();
    }

    private Func<object, string, Task<IEnumerable<string>>> FieldValidation => ValidateFieldAsync;

    // Each picker reports only its own problem. The API sees one combined start, so which
    // input is empty is a UI concern; the combined start's rules (and any server error for
    // it) are shown once, on the date picker, when both inputs hold a usable value.
    private async Task<IEnumerable<string>> ValidateFieldAsync(object model, string propertyName)
    {
        switch (propertyName)
        {
            case nameof(InterviewFormModel.Date):
                if (_model.Date is null)
                    return ["Date is required."];

                // The time picker reports a missing or non-existent time.
                if (_model.Time is null || IsNonexistentLocalTime())
                    return [];

                propertyName = nameof(IInterviewDetailsCommand.ScheduledStartUtc);
                break;

            case nameof(InterviewFormModel.Time):
                if (_model.Time is null)
                    return ["Time is required."];

                return IsNonexistentLocalTime()
                    ? ["That time doesn't exist in your time zone (daylight saving). Choose another time."]
                    : [];
        }

        return IsEditMode
            ? await ValidatePropertyAsync(UpdateValidator, ToUpdateCommand(), propertyName)
            : await ValidatePropertyAsync(CreateValidator, ToCreateCommand(), propertyName);
    }

    // A new date can make the chosen time valid or invalid (daylight saving), but MudBlazor
    // only revalidates the field that changed, so revalidate the time picker as well.
    private async Task OnDateChangedAsync()
    {
        ClearServerError(nameof(IInterviewDetailsCommand.ScheduledStartUtc));

        if (_timePicker is not null && _model.Time is not null)
            await _timePicker.ValidateAsync();
    }

    private bool IsNonexistentLocalTime()
    {
        return _model is { Date: { } date, Time: { } time }
               && Clock.TimeZone.IsInvalidTime(date.Date + time);
    }

    private DateTime ScheduledStartUtc =>
        _model is { Date: { } date, Time: { } time } && !IsNonexistentLocalTime()
            ? Clock.ToUtc(DateOnly.FromDateTime(date), TimeOnly.FromTimeSpan(time))
            : default;

    private InterviewFormModel From(InterviewResponse response)
    {
        var local = Clock.ToUserTime(response.ScheduledStartUtc);
        return new InterviewFormModel
        {
            InterviewType = response.InterviewType,
            Date = local.Date,
            Time = local.TimeOfDay,
            DurationMinutes = response.DurationMinutes,
            Interviewer = response.Interviewer,
            LocationOrMeetingUrl = response.LocationOrMeetingUrl,
            Status = response.Status,
            Notes = response.Notes
        };
    }

    private record InterviewFormModel
    {
        public InterviewType InterviewType { get; set; }
        public DateTime? Date { get; set; }
        public TimeSpan? Time { get; set; }
        public int? DurationMinutes { get; set; }
        public string? Interviewer { get; set; }
        public string? LocationOrMeetingUrl { get; set; }
        public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;
        public string? Notes { get; set; }
    }

    private CreateInterviewCommand ToCreateCommand() => new(
        InterviewType: _model.InterviewType,
        ScheduledStartUtc: ScheduledStartUtc,
        DurationMinutes: _model.DurationMinutes,
        Interviewer: _model.Interviewer,
        LocationOrMeetingUrl: _model.LocationOrMeetingUrl,
        Notes: _model.Notes
    );

    private UpdateInterviewCommand ToUpdateCommand() => new(
        InterviewType: _model.InterviewType,
        ScheduledStartUtc: ScheduledStartUtc,
        DurationMinutes: _model.DurationMinutes,
        Interviewer: _model.Interviewer,
        LocationOrMeetingUrl: _model.LocationOrMeetingUrl,
        Status: _model.Status,
        Notes: _model.Notes
    );
}