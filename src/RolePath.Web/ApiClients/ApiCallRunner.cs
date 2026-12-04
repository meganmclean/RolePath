using System.Net;
using RolePath.Application.Common;

namespace RolePath.Web.ApiClients;

public sealed class ApiCallRunner(ILoggerFactory loggerFactory) : IApiCallRunner
{
    public const string DefaultFailureMessage = "Something went wrong. Please try again.";

    private readonly ILogger _logger = loggerFactory.CreateLogger<ApiCallRunner>();

    public async Task<ApiCallResult<T>> RunAsync<T>(Func<Task<T>> call,
        string failureMessage = DefaultFailureMessage, Func<ApiException, string?>? mapError = null,
        CancellationToken ct = default)
    {
        try
        {
            return new ApiCallResult<T> { Value = await call() };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new ApiCallResult<T> { Cancelled = true };
        }
        catch (Exception ex)
        {
            var (message, fieldErrors) = Describe(ex, failureMessage, mapError);
            var api = ex as ApiException;
            
            return new ApiCallResult<T>
            {
                ErrorMessage = message, 
                FieldErrors = fieldErrors,
                ErrorCode = api?.Code,
                StatusCode = api?.StatusCode,
            };
        }
    }

    public async Task<ApiCallResult> RunAsync(Func<Task> call,
        string failureMessage = DefaultFailureMessage, Func<ApiException, string?>? mapError = null,
        CancellationToken ct = default)
    {
        return await RunAsync<object?>(async () =>
        {
            await call();
            return null;
        }, failureMessage, mapError, ct);
    }

    private (string Message, IReadOnlyDictionary<string, string[]>? FieldErrors) Describe(
        Exception ex, string failureMessage, Func<ApiException, string?>? mapError)
    {
        switch (ex)
        {
            // Not signed in, from either the API (401) or the request factory.
            // Handled before mapError so components can't change this message.
            case UnauthorizedAccessException:
            case ApiException { StatusCode: HttpStatusCode.Unauthorized }:
                _logger.LogInformation("API call rejected: the user is not authenticated");
                return (ApiErrorMessages.SessionExpired, null);

            // Validation failures: the field errors are shown against their inputs
            case ApiException { StatusCode: HttpStatusCode.BadRequest, Errors.Count: > 0 } api:
                _logger.LogInformation("API validation failed ({Code}), trace {TraceId}", api.Code, api.TraceId);
                return (ApiErrorMessages.ValidationFailed, api.Errors);


            // Everything else from the API: the component's mapping first, then the generic defaults
            case ApiException { StatusCode: < HttpStatusCode.InternalServerError } api:
                _logger.LogInformation("API returned {StatusCode} ({Code}), trace {TraceId} ", (int)api.StatusCode,
                    api.Code, api.TraceId);
                return (mapError?.Invoke(api)
                        ?? ApiErrorMessages.ForCode(api.Code)
                        ?? StatusFallback(api.StatusCode)
                        ?? failureMessage,
                    null);

            case ApiException api:
                _logger.LogError("API failed with {StatusCode} ({Code}), trace {TraceId} ", (int)api.StatusCode, api.Code, api.TraceId);
                return (api.TraceId is null ? failureMessage : $"{failureMessage} (Reference: {api.TraceId})", null);

            case HttpRequestException:
                _logger.LogWarning(ex, "Unable to connect to the API");
                return (ApiErrorMessages.ConnectionFailed, null);

            case OperationCanceledException:
                // The caller's own cancellation was already handled in RunAsync,
                // so this is a timeout (HttpClient's Timeout elapsed).
                _logger.LogWarning(ex, "API request timed out");
                return (ApiErrorMessages.ConnectionFailed, null);
            default:
                _logger.LogError(ex, "Unexpected failure calling the API");
                return (failureMessage, null);
        }
    }

    private static string? StatusFallback(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Forbidden => ApiErrorMessages.ForCode(ApiErrorCodes.Forbidden),
        HttpStatusCode.NotFound => ApiErrorMessages.ForCode(ApiErrorCodes.NotFound),
        _ => null
    };
}