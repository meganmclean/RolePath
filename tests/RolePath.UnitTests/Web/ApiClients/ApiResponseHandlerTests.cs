using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RolePath.Application.Common;
using RolePath.UnitTests.Infrastructure;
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
        using var response = HttpResponses.Empty(statusCode);
        
        await ApiResponseHandler.EnsureSuccessAsync(response);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenProblemDetailsReturned_ThrowsApiException()
    {
        using var response = HttpResponses.Problem(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError, "Something broke");
        
        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        exception.Which.Detail.Should().Be("Something broke");
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenBusinessErrorCodeReturned_PreservesCode()
    {
        using var response = HttpResponses.Problem(HttpStatusCode.Conflict, ApiErrorCodes.DuplicateCompanyName);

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

        using var response = HttpResponses.Problem(HttpStatusCode.BadRequest, errors: expectedErrors); 
            
        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.Errors.Should().BeEquivalentTo(expectedErrors);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenResponseIsNotProblemDetails_ThrowsApiException()
    {
        using var response = HttpResponses.Text("Internal Server Error", HttpStatusCode.InternalServerError);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }
    
    [Fact]
    public async Task EnsureSuccessAsync_WhenResponseBodyIsEmpty_ThrowsApiException()
    {
        using var response = HttpResponses.Text("Internal Server Error", HttpStatusCode.InternalServerError);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);

        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenTraceIdIsReturned_PreservesTraceId()
    {
        const string traceId = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";

        using var response = HttpResponses.Problem(HttpStatusCode.InternalServerError, traceId: traceId);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.TraceId.Should().Be(traceId);
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenCodeIsNotAString_SetsCodeToNull()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "The item was not found",
            Extensions =
            {
                ["Code"] = 404
            }
        };

        // Doesn't use HttpResponses.Problem because it tests "Code" as a number
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound);
        response.Content = JsonContent.Create(problem, mediaType: new MediaTypeHeaderValue("application/problem+json"));

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();

        exception.Which.Code.Should().BeNull();
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenValidationErrorsReturned_ErrorsAreCaseInsensitive()
    {
        var problem = new HttpValidationProblemDetails
        {
            Errors = new Dictionary<string, string[]>
            {
                ["AppliedOn"] = ["An applied date is required for this status."]
            },
            Status = StatusCodes.Status400BadRequest
        };

        using var response = HttpResponses.Problem(HttpStatusCode.BadRequest, errors: problem.Errors);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.Errors.Should().ContainKey("appliedOn");
        exception.Which.Errors["appliedOn"].Should().ContainSingle()
            .Which.Should().Be("An applied date is required for this status.");
    }

    [Fact]
    public async Task EnsureSuccessAsync_WhenNoValidationErrors_ErrorsIsEmpty()
    {
        using var response = HttpResponses.Problem(HttpStatusCode.Conflict, ApiErrorCodes.ConcurrencyConflict);

        Func<Task> act = () => ApiResponseHandler.EnsureSuccessAsync(response);
        
        var exception = await act.Should().ThrowAsync<ApiException>();
        
        exception.Which.Errors.Should().NotBeNull();
        exception.Which.Errors.Should().BeEmpty();
    }
}