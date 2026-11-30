namespace RolePath.Web.ApiClients;

public class ApiMessages
{
    public const string SessionExpired = "Your session is no longer valid. Please sign in again.";
    public const string Forbidden = "You do not have permission to perform this action.";
    public const string ConnectionFailed = "Unable to communicate with the server. Please try again.";
    public const string NotFound = "This item no longer exists.";
    public const string ConcurrencyConflict =
        "This application was updated after you opened it. Your changes haven't been saved. " +
        "Reload the application to see the latest information before editing again.";
    public const string Generic = "An unexpected error occurred. Please try again.";
}