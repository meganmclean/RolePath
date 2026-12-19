using RolePath.Application.Common;

namespace RolePath.Web.ApiClients;

public static class ApiErrorMessages
{
    public const string SessionExpired = "Your session is no longer valid. Please sign in again to continue.";
    public const string ConnectionFailed = "Unable to reach the server. Please check your connection and try again.";
    public const string ValidationFailed = "Please correct the highlighted fields.";

    private static readonly Dictionary<string, string> ByCode = new()
    {
        [ApiErrorCodes.CompanyNotFound] = "This company no longer exists.",
        [ApiErrorCodes.JobApplicationNotFound] = "This job application no longer exists.",
        [ApiErrorCodes.InterviewNotFound] = "This interview no longer exists.",
        [ApiErrorCodes.FollowUpNotFound] = "This follow-up no longer exists.",
        [ApiErrorCodes.DuplicateCompanyName] = "A company with this name already exists.",
        [ApiErrorCodes.CompanyHasApplications] =
            "This company has job applications. Delete or reassign them before deleting the company.",
        [ApiErrorCodes.ConcurrencyConflict] =
            "Someone else changed this while you had it open. Reload to see the latest version, then try again.",
        [ApiErrorCodes.Forbidden] = "You do not have permission to perform this action.",
        [ApiErrorCodes.NotFound] = "This item no longer exists.",
        [ApiErrorCodes.InvalidRequest] = "The request could not be processed. Please try again.",
        [ApiErrorCodes.InvalidStatusTransition] =
            "That status change is not allowed from the application's current status."
    };

    public static string? ForCode(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var message) ? message : null;
}