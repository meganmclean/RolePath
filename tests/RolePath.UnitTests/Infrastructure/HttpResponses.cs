using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Tests.Shared.Infrastructure;

namespace RolePath.UnitTests.Infrastructure;

internal static class HttpResponses
{
    public static HttpResponseMessage Json<T>(T body, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(body, options: TestJsonOptions.Default)
        };
    }

    public static HttpResponseMessage RawJson(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    public static HttpResponseMessage Problem(
        HttpStatusCode status,
        string? code = null,
        string? detail = null,
        string? traceId = null,
        IDictionary<string, string[]>? errors = null)
    {
        ProblemDetails problem = errors is null
            ? new ProblemDetails()
            : new HttpValidationProblemDetails(errors);

        problem.Status = (int)status;
        problem.Detail = detail;

        if (code is not null)
            problem.Extensions["code"] = code;

        if (traceId is not null)
            problem.Extensions["traceId"] = traceId;

        return new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(
                problem,
                problem.GetType(),
                new MediaTypeHeaderValue("application/problem+json"),
                TestJsonOptions.Default)
        };
    }

    public static HttpResponseMessage Text(string text, HttpStatusCode status)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(text, Encoding.UTF8, "text/plain")
        };
    }
    
    public static HttpResponseMessage Empty(HttpStatusCode status = HttpStatusCode.NoContent)
    {
        return new HttpResponseMessage(status);
    }
}