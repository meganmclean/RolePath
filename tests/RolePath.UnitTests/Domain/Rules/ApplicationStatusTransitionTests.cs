using FluentAssertions;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;
using static RolePath.Domain.Enums.ApplicationStatus;
    
namespace RolePath.UnitTests.Domain.Rules;

public class ApplicationStatusTransitionTests
{
    private static readonly HashSet<(ApplicationStatus From, ApplicationStatus To)> AllowedPairs =
    [
        (Interested, Applied),
        (Interested, Withdrawn),
        (Applied, Interviewing),
        (Applied, Offered), 
        (Applied, Rejected),
        (Applied, Withdrawn),
        (Interviewing, Applied),
        (Interviewing, Offered),
        (Interviewing, Rejected),
        (Interviewing, Withdrawn),
        (Offered, Interviewing),
        (Offered, Accepted),
        (Offered, Rejected),
        (Offered, Withdrawn),
        (Accepted, Applied),
        (Accepted, Interviewing),
        (Rejected, Applied),
        (Rejected, Interviewing),
        (Withdrawn, Applied),
        (Withdrawn, Interviewing)
    ];

    public static TheoryData<ApplicationStatus, ApplicationStatus, bool> AllPairs()
    {
        var data = new TheoryData<ApplicationStatus, ApplicationStatus, bool>();
        
        foreach(var from in Enum.GetValues<ApplicationStatus>())
        foreach (var to in Enum.GetValues<ApplicationStatus>())
            data.Add(from, to, AllowedPairs.Contains((from, to)));
        
        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void CanTransition_ForEveryPair_MatchedSpecification(ApplicationStatus from, ApplicationStatus to,
        bool expected)
    {
        ApplicationStatusTransitions.CanTransition(from, to).Should().Be(expected);
            
    }

    [Theory]
    [InlineData(Interested, false)]
    [InlineData(Applied, false)]
    [InlineData(Interviewing, false)]
    [InlineData(Offered, false)]
    [InlineData(Accepted, true)]
    [InlineData(Rejected, true)]
    [InlineData(Withdrawn, true)]
    public void IsTerminal_ForEachStatus_MatchesSpecification(ApplicationStatus status, bool expected)
    {
        ApplicationStatusTransitions.IsTerminal(status).Should().Be(expected);
    }

    [Fact]
    public void Allowed_Next_WithUndefinedStatus_Throws()
    {
        ((Action)(() => ApplicationStatusTransitions.AllowedNext((ApplicationStatus)99))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void AllowedNext_ForOffered_ReturnsLifecycleOrder()
    {
        var next = ApplicationStatusTransitions.AllowedNext(Offered);
        
        next.Should().Equal(Interviewing, Accepted, Rejected, Withdrawn);
    }
}