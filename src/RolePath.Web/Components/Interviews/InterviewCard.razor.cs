using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common.Time;
using RolePath.Application.Interviews.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.Formatting;

namespace RolePath.Web.Components.Interviews;

public partial class InterviewCard : ComponentBase
{
    [Inject]
    private IUserClock Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public InterviewResponse Interview { get; set; } = default!;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<InterviewResponse> OnEdit { get; set; }

    [Parameter]
    public EventCallback<InterviewResponse> OnDelete { get; set; }

    private DateTime LocalStart =>
        Clock.ToUserTime(Interview.ScheduledStartUtc);

    private Task EditAsync() =>
        OnEdit.InvokeAsync(Interview);

    private Task DeleteAsync() =>
        OnDelete.InvokeAsync(Interview);

    private static string FormatDuration(int minutes)
    {
        if (minutes < 60)
            return $"{minutes} min";

        var hours = minutes / 60;
        var remainingMinutes = minutes % 60;

        return remainingMinutes == 0
            ? $"{hours} hr"
            : $"{hours} hr {remainingMinutes} min";
    }

    private bool HasMeetingLink => ExternalLinks.IsHttpUrl(Interview.LocationOrMeetingUrl);

    private static Color GetStatusColor(InterviewStatus status) =>
        status switch
        {
            InterviewStatus.Scheduled => Color.Info,
            InterviewStatus.Completed => Color.Success,
            InterviewStatus.Cancelled => Color.Warning,
            _ => Color.Default
        };

    private static string GetTypeIcon(InterviewType type) =>
        type switch
        {
            InterviewType.Phone => Icons.Material.Outlined.Phone,
            InterviewType.Video => Icons.Material.Outlined.Videocam,
            InterviewType.InPerson => Icons.Material.Outlined.Groups,
            InterviewType.Technical => Icons.Material.Outlined.Code,
            _ => Icons.Material.Outlined.Event
        };
}