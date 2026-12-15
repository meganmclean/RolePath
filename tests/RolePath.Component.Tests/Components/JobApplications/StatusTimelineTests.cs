using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using NSubstitute;
using RolePath.Application.Common.Time;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.JobApplications;

public class StatusTimelineTests
{
    [Fact]
    public async Task Render_WithEntries_ShowsUserLocalTime()
    {
        await using var context = new ComponentTestContext();

        // Not Perth (dev machine) or UTC (CI), so formatting in server time fails wherever this runs.
        context.Services.AddSingleton<IUserClock>(
            new FixedUserClock(context.Clock.Today, timeZoneId: "America/New_York"));

        var applicationId = Guid.NewGuid();
        var changedAtUtc = new DateTime(2026, 12, 8, 20, 30, 0, DateTimeKind.Utc);

        context.JobApplicationApiClient.GetStatusHistoryAsync(applicationId, Arg.Any<CancellationToken>())
            .Returns([StatusHistoryEntries.Create(changedAtUtc: changedAtUtc)]);

        var timeline = context.Render<StatusTimeline>(parameters => parameters
            .Add(p => p.ApplicationId, applicationId)
            .Add(p => p.Version, Guid.NewGuid()));

        timeline.WaitForAssertion(() =>
            timeline.Find(".mud-timeline").TextContent.Should().Contain("08 Dec 2026 3:30 PM"));
    }
}