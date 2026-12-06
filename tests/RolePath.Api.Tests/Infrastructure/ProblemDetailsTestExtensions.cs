using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace RolePath.Api.Tests.Infrastructure;

internal static class ProblemDetailsTestExtensions
{
    public static string? Code(this ProblemDetails problem) => GetStringExtension(problem, "code");
    
    public static string? TraceId(this ProblemDetails problem) => GetStringExtension(problem, "traceId");

    private static string? GetStringExtension(ProblemDetails problem, string key) =>
        problem.Extensions.TryGetValue(key, out var value) && value is JsonElement element
            ? element.GetString()
            : null;
}