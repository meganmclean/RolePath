using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Rules;

public static class JobApplicationDateRules
{
    public static bool RequiresAppliedOn(ApplicationStatus status)
    {
        return status is ApplicationStatus.Applied or
            ApplicationStatus.Interviewing or
            ApplicationStatus.Offered or
            ApplicationStatus.Accepted or
            ApplicationStatus.Rejected;
    }
}