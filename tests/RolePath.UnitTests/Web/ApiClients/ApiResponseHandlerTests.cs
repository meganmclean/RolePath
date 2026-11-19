using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Web.ApiClients;

namespace RolePath.UnitTests.Web.ApiClients;

public class ApiResponseHandlerTests
{
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task EnsureSuccessAsync_WhenSuccessful_DoesNotThrow(HttpStatusCode statusCode)
    {
        using var response = new HttpResponseMessage(statusCode);
        
        await ApiResponseHandler.EnsureSuccessAsync(response);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenProblemDetailsReturned_ThrowsApiException()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
            })
        };

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenBusinessErrorCodeReturned_PreservesCode()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = JsonContent.Create(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Extensions =
                {
                    ["code"] = "company_name_duplicate"
                }
            })
        };

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);

        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.Conflict);
        exception.Which.Code.Should().Be("company_name_duplicate");
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenValidationErrorsReturned_ThrowsApiException()
    {
        var expectedErrors = new Dictionary<string, string[]>
        {
            ["Name"] = ["Company name must be between 2 and 150 characters."],
            ["WebsiteUrl"] = ["Website URL must be a valid absolute HTTP or HTTPS URL."]
        };

        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = JsonContent.Create(new HttpValidationProblemDetails(expectedErrors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed"
            })
        };

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.Errors.Should().BeEquivalentTo(expectedErrors);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenResponseIsNotProblemDetails_ThrowsApiException()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Internal Server Error", Encoding.UTF8, "text/plain")
        };

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }
    
    [Fact]
    public async Task EnsureSuccessAsync_WhenResponseBodyIsEmpty_ThrowsApiException()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.InternalServerError);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);

        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }
}