using System.Net;

namespace RolePath.Web.ApiClients;

public sealed class ApiException(
    HttpStatusCode statusCode,
    string message,
    string? code,
    IReadOnlyDictionary<string, string[]>? errors = null) : Exception
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string Message { get; set; }
    public string? Code { get; } = code;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors ?? new Dictionary<string, string[]>();
}