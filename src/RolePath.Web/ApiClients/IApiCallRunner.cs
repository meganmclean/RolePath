namespace RolePath.Web.ApiClients;

public interface IApiCallRunner
{
    Task<ApiCallResult<T>> RunAsync<T>(Func<Task<T>> call,
        string failureMessage = ApiCallRunner.DefaultFailureMessage,
        Func<ApiException, string?>? mapError = null, CancellationToken ct = default);
    
    Task<ApiCallResult> RunAsync(Func<Task> call, string failureMessage = ApiCallRunner.DefaultFailureMessage,
        Func<ApiException, string?>? mapError = null, CancellationToken ct = default);
}