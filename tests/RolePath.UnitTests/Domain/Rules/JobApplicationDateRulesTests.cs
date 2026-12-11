using FluentAssertions;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;

namespace RolePath.UnitTests.Domain.Rules;

public class JobApplicationDateRulesTests
{
    [Theory]
    [InlineData(ApplicationStatus.Interested, false)]
    [InlineData(ApplicationStatus.Applied, true)]
    [InlineData(ApplicationStatus.Interviewing, true)]
    [InlineData(ApplicationStatus.Offered, true)]
    [InlineData(ApplicationStatus.Accepted, true)]
    [InlineData(ApplicationStatus.Rejected, true)]
    [InlineData(ApplicationStatus.Withdrawn, false)]
    public void RequiresAppliedOn_ForEachStatus_MatchesSpecification(ApplicationStatus status, bool expected)
    {
        JobApplicationDateRules.RequiresAppliedOn(status).Should().Be(expected);
    }
}