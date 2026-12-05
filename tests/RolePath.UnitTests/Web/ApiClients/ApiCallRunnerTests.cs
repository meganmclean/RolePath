using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using RolePath.Application.Common;
using RolePath.Web.ApiClients;

namespace RolePath.UnitTests.Web.ApiClients;

public class ApiCallRunnerTests
{
    private const string FailureMessage = "Unable to save the company. Please try again.";
    
    private readonly ApiCallRunner _runner = new (NullLoggerFactory.Instance);
    
    private static ApiException ApiError(
        HttpStatusCode status,
        string? code = null, 
        string? traceId = null,
        IReadOnlyDictionary<string, string[]>? errors = null) => 
        new(status, code, detail: null, traceId, errors);

    [Fact]
    public async Task RunAsync_WhenCallSucceeds_ReturnsValue()
    {
        var result = await _runner.RunAsync(() => Task.FromResult("ok"), FailureMessage);
        
        result.Succeeded.Should().BeTrue();
        result.Cancelled.Should().BeFalse();
        result.Value.Should().Be("ok");
        result.ErrorMessage.Should().BeNull();
        result.ErrorCode.Should().BeNull();
        result.StatusCode.Should().BeNull();
        result.FieldErrors.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenCallerCancels_ReturnsCancelled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await _runner.RunAsync(
            () => Task.FromCanceled<string>(cts.Token),
            FailureMessage,
            ct: cts.Token);
        
        result.Cancelled.Should().BeTrue();
        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenUserIsNotAuthenticated_ReturnsSessionExpired()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.Unauthorized),
            FailureMessage);
        
        result.ErrorMessage.Should().Be(ApiErrorMessages.SessionExpired);
    }
    
    [Fact]
    public async Task RunAsync_When401AndMapErrorProvided_StillReturnsSessionExpired()
    {
        var mapErrorCalled = false;
        
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.Unauthorized, ApiErrorCodes.Unauthenticated), 
            FailureMessage,
            mapError: _ =>
            {
                mapErrorCalled = true;
                return "Component override";
            });
        
        result.ErrorMessage.Should().Be(ApiErrorMessages.SessionExpired);
        mapErrorCalled.Should().BeFalse("session expiry must not be overridable by components.");
    }

    [Fact]
    public async Task RunAsync_WhenValidationFails_ReturnsValidationMessageAndFieldErrors()
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Name"] = ["Company name is required"]
        };
        
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, errors: errors),
            FailureMessage,
            mapError: _ => "Component override");
        
        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be(ApiErrorMessages.ValidationFailed);
        result.ErrorCode.Should().Be(ApiErrorCodes.ValidationFailed);
        result.FieldErrors.Should().ContainKey("Name");
        result.FieldErrors["Name"].Should().ContainSingle()
            .Which.Should().Contain("Company name is required");
    }

    [Fact]
    public async Task RunAsync_WhenKnownCode_ReturnsCatalogMessage()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.Conflict, ApiErrorCodes.DuplicateCompanyName),
            FailureMessage);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be(ApiErrorMessages.ForCode(ApiErrorCodes.DuplicateCompanyName));
        result.ErrorCode.Should().Be(ApiErrorCodes.DuplicateCompanyName);
        result.FieldErrors.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenMapErrorReturnsMessage_UsesIt()
    {
        ApiException? received = null;
        
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.Conflict, ApiErrorCodes.ConcurrencyConflict),
            FailureMessage,
            mapError: ex =>
            {
                received = ex;
                return "Component override";
            });
        
        result.ErrorMessage.Should().Be("Component override");
        received!.Code.Should().Be(ApiErrorCodes.ConcurrencyConflict);
    }

    [Fact]
    public async Task RunAsync_WhenMapErrorReturnsNull_FallsBackToCatalog()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.Conflict, ApiErrorCodes.DuplicateCompanyName),
            FailureMessage,
            mapError: _ => null);
        
        result.ErrorMessage.Should().Be(ApiErrorMessages.ForCode(ApiErrorCodes.DuplicateCompanyName));
    }

    [Fact]
    public async Task RunAsync_When404WithoutCode_ReturnsStatusFallback()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.NotFound),
            FailureMessage);
        
        result.ErrorMessage.Should().Be(ApiErrorMessages.ForCode(ApiErrorCodes.NotFound));
        result.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenUnknown4xxWithoutCode_ReturnsFailureMessage()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.UnprocessableEntity),
            FailureMessage);
        
        result.ErrorMessage.Should().Be(FailureMessage);
        result.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenServerErrorWithTraceId_IncludesReference()
    {
        const string traceId = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";

        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError, traceId),
            FailureMessage);
        
        result.ErrorMessage.Should().StartWith(FailureMessage);
        result.ErrorMessage.Should().Contain($"(Reference: {traceId})");
        result.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task RunAsync_WhenServerErrorWithoutTraceId_ReturnsFailureMessage()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError),
            FailureMessage);
        
        result.ErrorMessage.Should().Be(FailureMessage);
    }

    [Fact]
    public async Task RunAsync_WhenApiUnreachable_ReturnsConnectionFailed()
    {
        var result = await _runner.RunAsync(
            () => throw new HttpRequestException(),
            FailureMessage);
        
        result.StatusCode.Should().Be(null);
        result.ErrorMessage.Should().Be(ApiErrorMessages.ConnectionFailed);
    }

    [Fact]
    public async Task RunAsync_WhenRequestTimesOut_ReturnsConnectionFailed()
    {
        using var cts = new CancellationTokenSource();

        var result = await _runner.RunAsync<string>(
            () => throw new TaskCanceledException(
                "The request was canceled due to the configured HttpClient.Timeout.",
                new TimeoutException()),
            FailureMessage,
            ct: cts.Token);
        
        result.Cancelled.Should().BeFalse("the caller didn't cancel; the request timed out");
        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be(ApiErrorMessages.ConnectionFailed);
        result.StatusCode.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_WhenUnexpectedException_ReturnsFailureMessage()
    {
        var result = await _runner.RunAsync<string>(
            () => throw new InvalidOperationException(),
            FailureMessage);
        
        result.ErrorMessage.Should().Be(FailureMessage);
    }

    [Fact]
    public async Task RunAsync_WhenApiException_SetsErrorCodeAndStatusCode()
    {
        var result = await _runner.RunAsync<string>(
            () => throw ApiError(HttpStatusCode.NotFound, ApiErrorCodes.CompanyNotFound),
            FailureMessage);
        
        result.StatusCode.Should().Be(HttpStatusCode.NotFound);
        result.ErrorCode.Should().Be(ApiErrorCodes.CompanyNotFound);
    }

    [Fact]
    public async Task RunAsync_WhenNotAnApiException_LeavesErrorCodeAndStatusCodeNull()
    {
        var result = await _runner.RunAsync<string>(
            () => throw new InvalidOperationException(), 
            FailureMessage);

        result.StatusCode.Should().BeNull();
        result.ErrorCode.Should().BeNull();
    }
    
    
    
}