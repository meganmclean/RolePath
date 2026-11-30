namespace RolePath.Web.ApiClients;

public class ApiCallResult
{
    public string? ErrorMessage { get; init; }
    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; init; }

    public bool Cancelled { get; init; }
    public bool Succeeded => ErrorMessage is null;
}

public sealed class ApiCallResult<T> : ApiCallResult
{
    public T? Value { get; init; }
}