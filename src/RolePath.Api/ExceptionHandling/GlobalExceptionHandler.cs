using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RolePath.Application.Common;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.JobApplications.Exceptions;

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
        var (statusCode, title, code) = exception switch
        {
            DuplicateCompanyNameException =>
                (StatusCodes.Status409Conflict, "Duplicate company name", ApiErrorCodes.DuplicateCompanyName),

            CompanyHasApplicationsException =>
                (StatusCodes.Status409Conflict, "Company has job applications", ApiErrorCodes.CompanyHasApplications),

            CompanyNotFoundException =>
                (StatusCodes.Status404NotFound, "Company not found", ApiErrorCodes.CompanyNotFound),

            ConcurrencyConflictException =>
                (StatusCodes.Status409Conflict, "Concurrency conflict", ApiErrorCodes.ConcurrencyConflict),

            JobApplicationNotFoundException =>
                (StatusCodes.Status404NotFound, "Job application not found", ApiErrorCodes.JobApplicationNotFound),

            InvalidJobApplicationException =>
                (StatusCodes.Status400BadRequest, "Invalid job application", ApiErrorCodes.InvalidJobApplication),

            _ => (0, null, null)
        };

        if (title is null || code is null)
            return false;

        _logger.LogWarning(exception, "Application error: {ErrorCode}", code);

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message
        };

        problem.Extensions["code"] = code;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}