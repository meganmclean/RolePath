using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Pages.JobApplications;

namespace RolePath.Component.Tests.Components.Pages.JobApplications;

public class JobApplicationDetailsTests
{
    [Fact]
    public async Task WhenLoading_ShowsProgressThenDetails()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create(jobTitle: "Platform Engineer");

        var pending = new TaskCompletionSource<JobApplicationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(pending.Task);

        var page = context.Render<JobApplicationDetails>(parameters => 
            parameters.Add(p => p.Id, application.Id));

        page.FindComponents<MudProgressCircular>().Should().ContainSingle();
        page.Markup.Should().NotContain("Platform Engineer");
        
        pending.SetResult(application);
        
        page.WaitForAssertion(() =>
        {
            page.FindComponents<MudProgressCircular>().Should().BeEmpty();
            page.Markup.Should().Contain("Platform Engineer");
        });
    }

    [Fact]
    public async Task WhenLoading_ShowsDetails()
    {
        await using var context = new ComponentTestContext();
        
        var application = JobApplicationResponses.Create(jobTitle: "Platform Engineer");
        
        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(application));
        
        var page =  context.Render<JobApplicationDetails>(parameters => parameters.Add(p => p.Id, application.Id));

        page.WaitForAssertion(() =>
        {
            page.FindComponents<MudProgressCircular>().Should().BeEmpty();
            page.FindComponents<MudAlert>().Should().BeEmpty();
            
            page.Markup.Should().Contain("Platform Engineer");
        });
    }

    [Fact]
    public async Task WhenInErrorState_CanTryAgainAndDataReturns()
    {
        await using var context = new ComponentTestContext();
        
        var application = JobApplicationResponses.Create("Platform Engineer");
        
        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<JobApplicationResponse>(new HttpRequestException("Connection refused")),
                _ => Task.FromResult(application));
        
        var page = context.Render<JobApplicationDetails>(parameters 
            => parameters.Add(p => p.Id, application.Id));
        
        page.WaitForAssertion(() =>
        {
            page.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ConnectionFailed);
            page.Markup.Should().NotContain("Platform Engineer");
        });

        page.FindComponents<MudProgressCircular>().Should().BeEmpty();
        
        var retryButton = page.FindAll("button").Single(b => b.TextContent.Trim() == "Try again");

        await retryButton.ClickAsync();
        
        page.WaitForAssertion(() =>
        {
            page.Markup.Should().Contain("Platform Engineer");
            page.FindAll(".mud-alert").Should().BeEmpty();
        });
        
        await context.JobApplicationApiClient.Received(2).GetByIdAsync(application.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenNotFound_NotFoundPageIsRequested()
    {
        await using var context = new ComponentTestContext();

        var navManager = context.Services.GetRequiredService<BunitNavigationManager>();
        
        var notFoundCalled = false;
        navManager.OnNotFound += (_, _) => notFoundCalled = true;

        var application = JobApplicationResponses.Create("Platform Engineer");

        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.NotFound, ApiErrorCodes.JobApplicationNotFound, null, null));
        
        var page = context.Render<JobApplicationDetails>(parameters 
            => parameters.Add(p => p.Id, application.Id));
                
        page.WaitForAssertion(() =>
        {
            notFoundCalled.Should().BeTrue();
        });
    }

    [Fact]
    public async Task WhenUnexpectedErrorWithTraceId_AlertShowsTraceId()
    {
        var traceId = "abc";
        
        await using var context = new ComponentTestContext();
        
        var application = JobApplicationResponses.Create("Platform Engineer");
        
        context.JobApplicationApiClient.GetByIdAsync(application.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.InternalServerError, ApiErrorCodes.UnexpectedError, null, traceId));
        
        var page = context.Render<JobApplicationDetails>(parameters => 
            parameters.Add(p => p.Id, application.Id));
        
        page.WaitForAssertion(() =>
        {
            page.FindComponent<MudAlert>().Should().NotBeNull();
            page.FindAll(".mud-alert").Should().ContainSingle(a => a.TextContent.Contains($"Reference: {traceId}"));
            
            page.FindComponents<MudProgressCircular>().Should().BeEmpty();
        });
    }
}