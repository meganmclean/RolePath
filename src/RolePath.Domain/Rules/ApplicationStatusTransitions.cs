using System.Collections.Frozen;
using RolePath.Domain.Enums;

namespace RolePath.Domain.Rules;

public static class ApplicationStatusTransitions
{
    private static readonly FrozenDictionary<ApplicationStatus, IReadOnlyList<ApplicationStatus>> Transitions = new Dictionary<ApplicationStatus, IReadOnlyList<ApplicationStatus>>
    {
        [ApplicationStatus.Interested] = [ApplicationStatus.Applied, ApplicationStatus.Withdrawn],
        [ApplicationStatus.Applied] =
        [
            ApplicationStatus.Interviewing, ApplicationStatus.Offered, 
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        ],
        [ApplicationStatus.Interviewing] =
        [
            ApplicationStatus.Applied, ApplicationStatus.Offered, 
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        ],
        [ApplicationStatus.Offered] =
        [
            ApplicationStatus.Interviewing, ApplicationStatus.Accepted, 
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        ],
        [ApplicationStatus.Accepted] = [ApplicationStatus.Applied, ApplicationStatus.Interviewing],
        [ApplicationStatus.Rejected] = [ApplicationStatus.Applied, ApplicationStatus.Interviewing],
        [ApplicationStatus.Withdrawn] = [ApplicationStatus.Applied, ApplicationStatus.Interviewing]
    }.ToFrozenDictionary();
    
    public static IReadOnlyList<ApplicationStatus> AllowedNext(ApplicationStatus status)
    {
        return Transitions.TryGetValue(status, out var next)
            ? next
            : throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown application status");
    }

    public static bool CanTransition(ApplicationStatus from, ApplicationStatus to)
    {
        return AllowedNext(from).Contains(to);
    }

    public static bool IsTerminal(ApplicationStatus status)
    {
        return status is ApplicationStatus.Accepted or ApplicationStatus.Rejected or ApplicationStatus.Withdrawn;
    }
}