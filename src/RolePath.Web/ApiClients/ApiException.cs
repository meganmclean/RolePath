using System.Net;

namespace RolePath.Web.ApiClients;

public sealed class ApiException(
    HttpStatusCode statusCode,
    string? code,
    string? detail,
    string? traceId,
    IReadOnlyDictionary<string, string[]>? errors = null)
    : Exception($"API request failed with {(int)statusCode} ({code ?? "no code"}).")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Code { get; } = code;
    public string? Detail { get; } = detail;
    public string? TraceId { get; } = traceId;
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();
}