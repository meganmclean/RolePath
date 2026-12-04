using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = CreateProblem(exception);

        if (problem is null)
            return false;

        _logger.LogInformation(
            "Request {Method} {Path} failed with {StatusCode} ({ErrorCode})",
            httpContext.Request.Method,
            httpContext.Request.Path,
            problem.Status,
            problem.Extensions["code"]);

        httpContext.Response.StatusCode = problem.Status!.Value;

        var written = await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        if (!written)
            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json",
                cancellationToken);

        return true;
    }

    private static ProblemDetails? CreateProblem(Exception exception) => exception switch
    {
        // Tied to one input: a validation problem keyed by field, 
        // the same shape as FluentValidation failures already use.
        BusinessRuleException { Field: { } field } rule => WithCode(new HttpValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    [field] = [rule.Message]
                })
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "One or more validation errors occurred."
                },
                rule.Code),

        BusinessRuleException rule => Problem(StatusCodes.Status400BadRequest, "Business rule violated", rule),
        NotFoundException notFound => Problem(StatusCodes.Status404NotFound, "Resource not found", notFound),
        ConflictException conflict => Problem(StatusCodes.Status409Conflict, "Conflict", conflict),

        BadHttpRequestException badRequest => WithCode(new ProblemDetails
        {
            Status = badRequest.StatusCode,
            Title = "Invalid request",
            Detail = "The request could not be read."
        }, ApiErrorCodes.InvalidRequest),

        UnauthorizedAccessException => WithCode(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthenticated",
        }, ApiErrorCodes.Unauthenticated),

        // Anything else is unexpected: let the default handler produce 500.
        _ => null
    };

    private static ProblemDetails Problem(int status, string title, RolePathException exception) =>
        WithCode(new ProblemDetails { Status = status, Title = title, Detail = exception.Message }, exception.Code);

    private static ProblemDetails WithCode(ProblemDetails problem, string code)
    {
        problem.Extensions["code"] = code;
        return problem;
    }
}