namespace RolePath.Application.Common;

public class ApiErrorCodes
{
    public const string DuplicateCompanyName = "company_name_duplicate";
    public const string CompanyHasApplications = "company_has_applications";
    public const string CompanyNotFound = "company_not_found";
    public const string ConcurrencyConflict = "concurrency_conflict";
    public const string JobApplicationNotFound = "job_application_not_found";
    public const string InvalidJobApplication = "invalid_job_application";
}