using System.Net;

namespace RolePath.Web.ApiClients;

public class ApiCallResult
{
    public string? ErrorMessage { get; init; }
    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; init; }
    
    /// <summary>
    /// The API's error code, when the failure came from an API response.
    /// </summary>
    public string? ErrorCode { get; init; }
    
    /// <summary>
    /// The Http status, when the failure came from an API response.
    /// </summary>
    public HttpStatusCode? StatusCode { get; init; }
    

    public bool Cancelled { get; init; }
    public bool Succeeded => ErrorMessage is null && !Cancelled;
}

public sealed class ApiCallResult<T> : ApiCallResult
{
    public T? Value { get; init; }
}