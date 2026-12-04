using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace RolePath.Web.ApiClients;

public static class ApiResponseHandler
{
    public static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct = default)
    {
        if (response.IsSuccessStatusCode)
            return;

        HttpValidationProblemDetails? problem = null;

        var mediaType = response.Content.Headers.ContentType?.MediaType;

        if (mediaType is "application/problem+json" or "application/json")
        {
            try
            {
                problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(options: ApiJsonOptions.Default, ct);
            }
            catch (JsonException)
            {
                // Not a Problem Details body. Fall back to HTTP status code alone.
            }
        }
        
        throw new ApiException(
            response.StatusCode,
            code: GetString(problem, "code"),
            detail: problem?.Detail,
            traceId: GetString(problem, "traceId"),
            errors: problem?.Errors is {Count: > 0 } errors
                ? new Dictionary<string, string[]>(errors, StringComparer.OrdinalIgnoreCase)
                : null
        );
    }

    private static string? GetString(ProblemDetails? problem, string key) =>
        problem?.Extensions.TryGetValue(key, out var value) == true
        && value is JsonElement { ValueKind: JsonValueKind.String } element
            ? element.GetString()
            : null;
}