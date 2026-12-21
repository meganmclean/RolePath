using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.FollowUps.Commands;
using RolePath.Domain.Rules;
using RolePath.Infrastructure.Persistence;
using RolePath.Infrastructure.Services;
using RolePath.Integration.Tests.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.FollowUps;

public class FollowUpServiceTests
{
    private readonly TestTime _time = new();

    private FollowUpService CreateService(ApplicationDbContext context) =>
        new(context, _time.Provider, _time.Clock);

    [Fact]
    public async Task Complete_WhenOpen_SetsCompletedAndUpdatedAtToNow()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var followUp = TestFollowUp.Create(application.Id);

        await context.SeedAsync(user, company, application, followUp);

        var response = await CreateService(context).CompleteAsync(application.Id, followUp.Id, user.Id);

        response.CompletedAtUtc.Should().Be(TestTime.NowUtc);

        var persisted = await context.FollowUps.AsNoTracking().SingleAsync(f => f.Id == followUp.Id);
        persisted.CompletedAtUtc.Should().Be(TestTime.NowUtc);
        persisted.UpdatedAtUtc.Should().Be(TestTime.NowUtc);
    }

    [Fact]
    public async Task Complete_WhenAlreadyCompleted_KeepsOriginalTimestamps()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        // Earlier than the clock, so an overwrite with "now" can't look like a kept value.
        var completedAtUtc = TestTime.NowUtc.AddDays(-1);
        var followUp = TestFollowUp.Create(application.Id, completedAtUtc: completedAtUtc);

        await context.SeedAsync(user, company, application, followUp);

        var response = await CreateService(context).CompleteAsync(application.Id, followUp.Id, user.Id);

        response.CompletedAtUtc.Should().Be(completedAtUtc);

        var persisted = await context.FollowUps
            .AsNoTracking()
            .SingleAsync(f => f.Id == followUp.Id);
        persisted.CompletedAtUtc.Should().Be(completedAtUtc);
        persisted.UpdatedAtUtc.Should().Be(followUp.UpdatedAtUtc);
    }

    [Fact]
    public async Task Reopen_WhenCompleted_ClearsCompletedAtAndSetsUpdatedAt()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        var completedAtUtc = TestTime.NowUtc.AddDays(-1);
        var followUp = TestFollowUp.Create(application.Id, completedAtUtc: completedAtUtc);

        await context.SeedAsync(user, company, application, followUp);

        var response = await CreateService(context).ReopenAsync(application.Id, followUp.Id, user.Id);

        response.CompletedAtUtc.Should().BeNull();

        var persisted = await context.FollowUps
            .AsNoTracking()
            .SingleAsync(f => f.Id == followUp.Id);

        persisted.CompletedAtUtc.Should().BeNull();
        persisted.UpdatedAtUtc.Should().Be(TestTime.NowUtc);
    }

    [Fact]
    public async Task Create_WithPaddedTitle_StoresTrimmedTitle()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await context.SeedAsync(user, company, application);

        var command = new CreateFollowUpCommand(
            Title: "  Test title  ",
            Description: null,
            DueOn: new DateOnly(2026, 12, 29));

        var response = await CreateService(context).CreateAsync(application.Id, command, user.Id);

        var persisted = await context.FollowUps
            .AsNoTracking()
            .SingleAsync(f => f.Id == response.Id);

        persisted.Title.Should().Be("Test title");
    }

    [Fact]
    public async Task Update_WithPaddedTitle_StoresTrimmedTitle()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var followUp = TestFollowUp.Create(application.Id);

        await context.SeedAsync(user, company, application, followUp);

        var command = new UpdateFollowUpCommand(
            Title: "  Test title  ",
            Description: null,
            DueOn: new DateOnly(2026, 12, 29));

        var response = await CreateService(context).UpdateAsync(application.Id, followUp.Id, command, user.Id);

        var persisted = await context.FollowUps
            .AsNoTracking()
            .SingleAsync(f => f.Id == response.Id);

        persisted.Title.Should().Be("Test title");
    }

    [Fact]
    public async Task GetOutstanding_GroupsByDueDateWithinWindow()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        var yesterday = TestTime.Today.AddDays(-1);
        var today = TestTime.Today;
        var todayPlusUpcomingDays = TestTime.Today.AddDays(FollowUpDueRules.UpcomingDays);
        var todayPlusUpcomingDaysPlusOne = TestTime.Today.AddDays(FollowUpDueRules.UpcomingDays + 1);

        var dueYesterday = TestFollowUp.Create(application.Id, dueOn: yesterday);
        var dueToday = TestFollowUp.Create(application.Id, dueOn: today);
        var dueOnLastUpcomingDay = TestFollowUp.Create(application.Id, dueOn: todayPlusUpcomingDays);
        var dueAfterWindow = TestFollowUp.Create(application.Id, dueOn: todayPlusUpcomingDaysPlusOne);

        await context.SeedAsync(user, company, application, dueYesterday, dueToday, dueOnLastUpcomingDay, dueAfterWindow);

        var response = await CreateService(context).GetOutstandingAsync(user.Id);

        response.Overdue.Select(f => f.Id).Should().Equal(dueYesterday.Id);
        response.DueToday.Select(f => f.Id).Should().Equal(dueToday.Id);
        response.Upcoming.Select(f => f.Id).Should().Equal(dueOnLastUpcomingDay.Id);

        var allIds = response.Overdue.Concat(response.DueToday).Concat(response.Upcoming).Select(f => f.Id);
        allIds.Should().NotContain(dueAfterWindow.Id);
    }

    [Fact]
    public async Task GetOutstanding_IncludesJobTitleAndCompanyName()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var dueToday = TestFollowUp.Create(application.Id, dueOn: TestTime.Today);

        await context.SeedAsync(user, company, application, dueToday);

        var outstanding = await CreateService(context).GetOutstandingAsync(user.Id);

        var item = outstanding.DueToday.Should().ContainSingle().Subject;
        item.JobTitle.Should().Be(application.JobTitle);
        item.CompanyName.Should().Be(company.Name);
    }

    [Fact]
    public async Task GetOutstanding_ExcludesCompletedAndArchived()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var archivedApplication = TestJobApplication.Create(user.Id, company.Id, isArchived: true);

        var completed = TestFollowUp.Create(application.Id, completedAtUtc: TestTime.NowUtc, dueOn: TestTime.Today);
        var forArchivedApplication = TestFollowUp.Create(archivedApplication.Id, dueOn: TestTime.Today);
        var shouldAppear = TestFollowUp.Create(application.Id, dueOn: TestTime.Today);

        await context.SeedAsync(user, company, application, archivedApplication, completed, forArchivedApplication,
            shouldAppear);

        var response = await CreateService(context).GetOutstandingAsync(user.Id);

        var allIds = response.Overdue.Concat(response.DueToday).Concat(response.Upcoming).Select(f => f.Id);

        allIds.Should().Equal([shouldAppear.Id],
            "completed follow-ups and those on archived applications are excluded");
    }

    [Fact]
    public async Task GetOutstanding_UsesUsersTodayNotUtcDate()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        // The UTC date is still TestTime.Today; the user's date has already moved on,
        // as it does in Perth every evening after 16:00 UTC.
        var usersToday = TestTime.Today.AddDays(1);
        _time.Clock.Today = usersToday;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var dueOnUsersToday = TestFollowUp.Create(application.Id, dueOn: usersToday);

        await context.SeedAsync(user, company, application, dueOnUsersToday);

        var response = await CreateService(context).GetOutstandingAsync(user.Id);

        response.DueToday.Select(f => f.Id).Should()
            .Equal([dueOnUsersToday.Id], "today is the user's date, not the UTC date");
    }

    [Fact]
    public async Task DeleteApplication_RemovesItsInterviewsAndFollowUps()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var interview = TestInterview.Create(application.Id);
        var followUp = TestFollowUp.Create(application.Id);

        await context.SeedAsync(user, company, application, interview, followUp);

        context.JobApplications.Remove(application);
        await context.SaveChangesAsync();

        var persistedFollowUp = await context.FollowUps
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == followUp.Id);

        persistedFollowUp.Should().BeNull();

        var persistedInterview = await context.Interviews
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == interview.Id);

        persistedInterview.Should().BeNull();

    }
}