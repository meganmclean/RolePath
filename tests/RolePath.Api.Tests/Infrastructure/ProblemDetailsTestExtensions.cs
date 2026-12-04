using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace RolePath.Api.Tests.Infrastructure;

public static class ProblemDetailsTestExtensions
{
    public static string? Code(this ProblemDetails problem) =>
        problem.Extensions.TryGetValue("code", out var value) && value is JsonElement element
            ? element.ToString()
            : null;
    
    public static string? TraceId(this ProblemDetails problem) =>
        problem.Extensions.TryGetValue("traceId", out var value) && value is JsonElement element
            ? element.ToString()
            : null;
}