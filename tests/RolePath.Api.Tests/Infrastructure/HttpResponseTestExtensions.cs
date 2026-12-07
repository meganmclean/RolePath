using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Tests.Shared;
using RolePath.Tests.Shared.Infrastructure;

namespace RolePath.Api.Tests.Infrastructure;

internal static class HttpResponseTestExtensions
{
    public static Task<ProblemDetails?> ReadProblemAsync(this HttpResponseMessage response)
    {
        return ReadJsonAsync<ProblemDetails>(response);
    }

    public static Task<HttpValidationProblemDetails?> ReadValidationProblemAsync(this HttpResponseMessage response)
    {
        return ReadJsonAsync<HttpValidationProblemDetails>(response);
    }

    public static Task<T?> ReadJsonAsync<T>(this HttpResponseMessage response)
    {
        return response.Content.ReadFromJsonAsync<T>(options: TestJsonOptions.Default);
    }
}