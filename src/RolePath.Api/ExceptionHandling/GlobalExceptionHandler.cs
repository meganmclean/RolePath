using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RolePath.Application.Companies;

namespace RolePath.Api.ExceptionHandling;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (title, code) = exception switch
        {
            DuplicateCompanyNameException =>
                ("Duplicate company name", "company_name_duplicate"),

            CompanyHasApplicationsException =>
                ("Company has job applications", "company_has_applications"),

            _ => (null, null)
        };

        if (title is null || code is null)
            return false;

        _logger.LogWarning(exception, "Business conflict: {ErrorCode}", code);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = title,
            Detail = exception.Message
        };

        problem.Extensions["code"] = code;

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            cancellationToken);

        return true;
    }
}