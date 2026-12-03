namespace RolePath.Application.Common;

public static class ApiErrorCodes
{
    public const string DuplicateCompanyName = "company_name_duplicate";
    public const string CompanyHasApplications = "company_has_applications";
    public const string CompanyNotFound = "company_not_found";
    public const string ConcurrencyConflict = "concurrency_conflict";
    public const string JobApplicationNotFound = "job_application_not_found";
    public const string InvalidJobApplication = "invalid_job_application";
    public const string AppliedOnRequired = "applied_on_required";
    public const string AppliedOnCannotBeRemoved = "applied_on_cannot_be_removed";
    public const string ValidationFailed = "validation_failed";
    public const string InvalidRequest = "invalid_request";
    public const string Unauthenticated = "unauthenticated";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string UnexpectedError = "unexpected_error";
}