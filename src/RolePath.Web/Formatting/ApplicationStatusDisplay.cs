using MudBlazor;
using RolePath.Domain.Enums;

namespace RolePath.Web.Formatting;

public static class ApplicationStatusDisplay
{
    public static Color GetStatusColour(ApplicationStatus status) =>
        status switch
        {
            ApplicationStatus.Interested => Color.Default,
            ApplicationStatus.Applied => Color.Info,
            ApplicationStatus.Interviewing => Color.Warning,
            ApplicationStatus.Offered => Color.Success,
            ApplicationStatus.Accepted => Color.Success,
            ApplicationStatus.Rejected => Color.Error,
            _ => Color.Default
        };
}