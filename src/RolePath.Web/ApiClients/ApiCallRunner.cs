using System.Net;

namespace RolePath.Web.ApiClients;

public sealed class ApiCallRunner(ILoggerFactory loggerFactory) : IApiCallRunner
{
    public const string DefaultFailureMessage = "Something went wrong. Please try again.";

    private readonly ILogger _logger = loggerFactory.CreateLogger<ApiCallRunner>();

    public async Task<ApiCallResult<T>> RunAsync<T>(Func<Task<T>> call,
        string failureMessage = DefaultFailureMessage, Func<ApiException, string?>? mapError = null, CancellationToken ct = default)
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
            return new ApiCallResult<T> { ErrorMessage = message, FieldErrors = fieldErrors };
        }
    }

    public async Task<ApiCallResult> RunAsync(Func<Task> call,
        string failureMessage = DefaultFailureMessage, Func<ApiException, string?>? mapError = null, CancellationToken ct = default)
    {
        return await RunAsync<object?>(async () => { await call(); return null; }, failureMessage, mapError, ct);
    }

    private (string Message, IReadOnlyDictionary<string, string[]>? FieldErrors) Describe(
        Exception ex, string failureMessage, Func<ApiException, string?>? mapError)
    {
        switch (ex)
        {
            // Validation failures: the field errors are shown against their inputs
            case ApiException { StatusCode: HttpStatusCode.BadRequest, Errors.Count: > 0 } api:
                return (api.Message,
                    new Dictionary<string, string[]>(api.Errors, StringComparer.OrdinalIgnoreCase));

            // Not signed in, from either the API (401) or the request factory.
            // Handled before mapError so components can't change this message.
            case UnauthorizedAccessException:
            case ApiException { StatusCode: HttpStatusCode.Unauthorized }:
                return (ApiMessages.SessionExpired, null);
            
            // Everything else from the API: the component's mapping first, then the generic defaults
            case ApiException api:
                var mapped = mapError?.Invoke(api) ?? api.StatusCode switch
                {
                    HttpStatusCode.NotFound => ApiMessages.NotFound,
                    HttpStatusCode.Forbidden => ApiMessages.Forbidden,
                    HttpStatusCode.Unauthorized => ApiMessages.SessionExpired,
                    _ => null,
                };
                
                if (mapped is null)
                    _logger.LogWarning("API returned {StatusCode}", (int)api.StatusCode);

                return (mapped ?? failureMessage, null);

            case HttpRequestException:
                _logger.LogWarning(ex, "Unable to connect to the API");
                return (ApiMessages.ConnectionFailed, null);

            case OperationCanceledException:
                // A timeout, not a user cancellation
                _logger.LogWarning(ex, "API request timed out or was cancelled");
                return (ApiMessages.ConnectionFailed, null);
            default:
                _logger.LogError(ex, "Unexpected failure calling the API");
                return (failureMessage, null);
        }
    }
}