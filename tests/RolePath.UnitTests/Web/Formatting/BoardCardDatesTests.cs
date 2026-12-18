using FluentAssertions;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Web.Formatting;

namespace RolePath.UnitTests.Web.Formatting;

public class BoardCardDatesTests
{
    [Theory]
    [InlineData(ApplicationStatus.Interested, "Created", 1)]
    [InlineData(ApplicationStatus.Applied, "Applied", 5)]
    [InlineData(ApplicationStatus.Interviewing, "Applied", 5)]
    [InlineData(ApplicationStatus.Offered, "Applied", 5)]
    [InlineData(ApplicationStatus.Accepted, "Updated", 9)]
    [InlineData(ApplicationStatus.Rejected, "Updated", 9)]
    [InlineData(ApplicationStatus.Withdrawn, "Updated", 9)]
    public void GetRelevantDate_ReturnsDateForStatus(ApplicationStatus status, string expectedLabel, int expectedDay)
    {
        var clock = new FixedUserClock(new DateOnly(2026, 12, 17), timeZoneId: "America/New_York");

        var card = new BoardCardResponse(
            Id: Guid.NewGuid(),
            CompanyName: "Lego",
            JobTitle: "Software Engineer",
            Status: status,
            CreatedAtUtc: new DateTime(2026, 12, 2, 2, 0, 0, DateTimeKind.Utc),
            AppliedOn: new DateOnly(2026, 12, 5),
            UpdatedAtUtc: new DateTime(2026, 12, 10, 2, 0, 0, DateTimeKind.Utc),
            Version: Guid.NewGuid());

        var relevant = clock.GetRelevantDate(card);

        relevant.Should().Be(new RelevantDate(expectedLabel, new DateOnly(2026, 12, expectedDay)));
    }
}