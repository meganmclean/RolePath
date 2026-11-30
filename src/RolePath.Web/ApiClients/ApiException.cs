using System.Net;

namespace RolePath.Web.ApiClients;

public sealed class ApiException(
    HttpStatusCode statusCode,
    string message,
    string? code,
    IReadOnlyDictionary<string, string[]>? errors = null) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Code { get; } = code;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors ?? new Dictionary<string, string[]>();
}