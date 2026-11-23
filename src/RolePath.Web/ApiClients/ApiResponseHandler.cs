using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace RolePath.Web.ApiClients;

public static class ApiResponseHandler
{
    public static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct = default)
    {
        if (response.IsSuccessStatusCode)
            return;

        ProblemDetails? problem = null;

        var mediaType = response.Content.Headers.ContentType?.MediaType;

        if (mediaType is "application/problem+json" or "application/json")
        {
            try
            {
                problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            }
            catch (JsonException)
            {
                // Fall back to HTTP status code
            }
        }
        
        var code = problem?.Extensions.TryGetValue("code", out var codeValue) == true
            ? codeValue?.ToString()
            : null;

        Dictionary<string, string[]>? errors = null;

        if (problem?.Extensions.TryGetValue(
                "errors", out var errorValues) == true && 
            errorValues is JsonElement { ValueKind: JsonValueKind.Object } element)
        {
            errors = element.Deserialize<Dictionary<string, string[]>>();
        }

        throw new ApiException(
            response.StatusCode,
            problem?.Detail ?? problem?.Title ?? $"API request failed ({(int)response.StatusCode}).", 
            code, 
            errors);
    }

}