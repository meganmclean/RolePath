using MudBlazor;
using RolePath.Domain.Enums;

namespace RolePath.Web.Formatting;

public static class ApplicationStatusDisplay
{
    public static Color GetStatusColour(ApplicationStatus status) =>
        status.ToString() switch
        {
            "Interested" => Color.Default,
            "Applied" => Color.Info,
            "Interviewing" => Color.Primary,
            "Offered" => Color.Success,
            "Accepted" => Color.Success,
            "Rejected" => Color.Error,
            "Withdrawn" => Color.Warning,
            _ => Color.Default
        };
}