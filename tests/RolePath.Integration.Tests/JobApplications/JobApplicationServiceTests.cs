using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Application.JobApplications.Queries;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Persistence;
using RolePath.Infrastructure.Services;
using RolePath.Integration.Tests.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.JobApplications;

public class JobApplicationServiceTests
{
    private readonly TestTime _time = new();

    private static readonly DateOnly StoredDate = TestTime.Today.AddDays(-10);
    private static readonly DateOnly SuppliedDate = TestTime.Today.AddDays(-3);

    private JobApplicationService CreateService(ApplicationDbContext context) =>
        new(context, _time.Provider, _time.Clock);

    [Fact]
    public async Task GetPagedAsync_AppliesFiltersAndPagination()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(user.Id);
        var otherCompany = TestCompany.Create(otherUser.Id, "Nike");

        var matching = CreateApplications(user.Id, company.Id, "Software Developer", 22);
        var differentTitle = CreateApplications(user.Id, company.Id, "Project Manager", 1);
        var archived = CreateApplications(user.Id, company.Id, "Software Developer Archived", 1, isArchived: true);
        var otherUsers = CreateApplications(otherUser.Id, otherCompany.Id, "Software Developer Other", 1);

        await context.SeedAsync([
            user, otherUser, company, otherCompany,
            .. matching, .. differentTitle, .. archived, .. otherUsers
        ]);

        var query = new JobApplicationQuery
        {
            Search = "Software Developer",
            Archived = ArchiveFilter.Active,
            PageNumber = 1,
            PageSize = 20
        };

        var service = CreateService(context);

        var firstPage = await service.GetPagedAsync(query, user.Id);
        var secondPage = await service.GetPagedAsync(query with { PageNumber = 2 }, user.Id);

        firstPage.TotalCount.Should().Be(22);
        firstPage.Items.Should().HaveCount(20);
        firstPage.PageNumber.Should().Be(1);
        firstPage.PageSize.Should().Be(20);
        firstPage.Items.Select(a => a.UpdatedAtUtc).Should().BeInDescendingOrder();

        secondPage.TotalCount.Should().Be(22);
        secondPage.Items.Should().HaveCount(2);
        secondPage.PageNumber.Should().Be(2);

        firstPage.Items.Concat(secondPage.Items)
            .Select(a => a.Id)
            .Should().BeEquivalentTo(matching.Select(a => a.Id));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsApplicationForOwner()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        var application = TestJobApplication.Create(user.Id, company.Id);

        await context.SeedAsync(user, company, application);

        var service = CreateService(context);

        var result = await service.GetByIdAsync(application.Id, user.Id);

        result.Should().NotBeNull();
        result.Id.Should().Be(application.Id);
        result.CompanyId.Should().Be(company.Id);
        result.CompanyName.Should().Be(company.Name);
        result.JobTitle.Should().Be(application.JobTitle);
        result.WorkArrangement.Should().Be(application.WorkArrangement);
        result.Status.Should().Be(application.ApplicationStatus);
    }

    [Fact]
    public async Task GetByIdAsync_WhenApplicationBelongsToAnotherUser_ReturnsNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(otherUser.Id);
        var application = TestJobApplication.Create(otherUser.Id, company.Id);

        await context.SeedAsync(user, otherUser, company, application);

        var service = CreateService(context);

        var result = await service.GetByIdAsync(application.Id, user.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_PersistsInitialStatusHistory()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await context.SeedAsync(user, company);

        var command = JobApplicationCommands.ValidCreate(company.Id);

        var service = CreateService(context);

        var result = await service.CreateAsync(command, user.Id);

        result.Status.Should().Be(ApplicationStatus.Interested);

        var history = await context.ApplicationStatusHistories
            .SingleAsync(h => h.JobApplicationId == result.Id);

        history.FromStatus.Should().BeNull();
        history.ToStatus.Should().Be(ApplicationStatus.Interested);
        history.ChangedAtUtc.Should().Be(TestTime.NowUtc);

        var persistedApplication = await context.JobApplications
            .SingleAsync(a => a.Id == result.Id);

        persistedApplication.Should().NotBeNull();
        persistedApplication.CompanyId.Should().Be(company.Id);
        persistedApplication.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task WhenCompanyBelongsToAnotherUser_CreateFails()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var company = TestCompany.Create(otherUser.Id);

        await context.SeedAsync(user, otherUser, company);

        var command = JobApplicationCommands.ValidCreate(company.Id);

        var service = CreateService(context);

        var act = () => service.CreateAsync(command, user.Id);

        await act.Should().ThrowAsync<CompanyNotFoundException>();
        (await context.JobApplications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesEditableFields()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        var application = TestJobApplication.Create(user.Id, company.Id);
        application.CreatedAtUtc = TestTime.NowUtc.AddDays(-2);
        application.UpdatedAtUtc = TestTime.NowUtc.AddDays(-1);

        await context.SeedAsync(user, company, application);

        var originalVersion = application.Version;
        var originalCreatedAt = application.CreatedAtUtc;

        var command = JobApplicationCommands.UpdateFor(application) with
        {
            JobTitle = "DevOps Engineer",
            JobUrl = "https://devops.com",
            Location = "Sydney",
            WorkArrangement = WorkArrangement.Remote,
            EmploymentType = EmploymentType.Casual
        };

        var service = CreateService(context);

        var result = await service.UpdateAsync(application.Id, command, user.Id);

        result.Should().NotBeNull();
        result.Id.Should().Be(application.Id);
        result.CompanyId.Should().Be(company.Id);
        result.JobTitle.Should().Be(command.JobTitle);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        // Editable fields updated
        persisted.JobTitle.Should().Be(command.JobTitle);
        persisted.JobUrl.Should().Be(command.JobUrl);
        persisted.Location.Should().Be(command.Location);
        persisted.WorkArrangement.Should().Be(command.WorkArrangement);
        persisted.EmploymentType.Should().Be(command.EmploymentType);

        // System-managed fields remain correct after introduction of mapperly
        persisted.UserId.Should().Be(user.Id);
        persisted.CreatedAtUtc.Should().Be(originalCreatedAt);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);
        persisted.IsArchived.Should().BeFalse();

        // Update metadata changes
        persisted.Version.Should().NotBe(originalVersion);
        persisted.UpdatedAtUtc.Should().Be(TestTime.NowUtc);
    }

    [Fact]
    public async Task WhenApplicationBelongsToAnotherUser_UpdateFails()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");

        var usersCompany = TestCompany.Create(user.Id);
        var otherUsersCompany = TestCompany.Create(otherUser.Id, "Nike");
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id);

        await context.SeedAsync(user, otherUser, usersCompany, otherUsersCompany, otherUsersApplication);

        var command = JobApplicationCommands.UpdateFor(otherUsersApplication) with { CompanyId = usersCompany.Id };

        var service = CreateService(context);

        var act = () => service.UpdateAsync(otherUsersApplication.Id, command, user.Id);

        await act.Should().ThrowAsync<JobApplicationNotFoundException>();
    }

    [Fact]
    public async Task WhenVersionIsStale_UpdateFails()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);

        await context.SeedAsync(user, company, application);

        var service = CreateService(context);

        var originalVersion = application.Version;

        var firstUpdate = JobApplicationCommands.UpdateFor(application) with
        {
            Version = originalVersion,
            EmploymentType = EmploymentType.Casual
        };

        var updated = await service.UpdateAsync(application.Id, firstUpdate, user.Id);

        updated.Version.Should().NotBe(originalVersion);

        // Attempt to use "stale" original version
        var staleUpdate = JobApplicationCommands.UpdateFor(application) with
        {
            Version = originalVersion,
            EmploymentType = EmploymentType.FullTime
        };

        var act = () => service.UpdateAsync(application.Id, staleUpdate, user.Id);

        await act.Should().ThrowAsync<ConcurrencyConflictException>();

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        persisted.EmploymentType.Should().Be(EmploymentType.Casual);
        persisted.Version.Should().Be(updated.Version);
    }

    [Fact]
    public async Task DeleteAsync_RemovesApplicationAndHistory()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await context.SeedAsync(user, company);

        var command = JobApplicationCommands.ValidCreate(company.Id);

        var service = CreateService(context);

        var application = await service.CreateAsync(command, user.Id);

        // Verify database-level cascading
        context.ChangeTracker.Clear();

        await service.DeleteAsync(application.Id, user.Id);

        var applicationExists = await context.JobApplications
            .AnyAsync(a => a.Id == application.Id);

        var historyExists = await context.ApplicationStatusHistories
            .AnyAsync(h => h.JobApplicationId == application.Id);

        historyExists.Should().BeFalse();
        applicationExists.Should().BeFalse();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task ArchiveOrRestore_UpdatesArchivedStateAndMetadata(bool initialState, bool expectedState)
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        var application = TestJobApplication.Create(user.Id, company.Id, isArchived: initialState);
        application.UpdatedAtUtc = TestTime.NowUtc.AddDays(-1);

        await context.SeedAsync(user, company, application);

        var originalVersion = application.Version;

        var service = CreateService(context);

        var result = initialState
            ? await service.RestoreAsync(application.Id, user.Id)
            : await service.ArchiveAsync(application.Id, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        persisted.IsArchived.Should().Be(expectedState);
        persisted.Version.Should().NotBe(originalVersion);
        persisted.UpdatedAtUtc.Should().Be(TestTime.NowUtc);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);

        result.IsArchived.Should().Be(expectedState);
        result.Version.Should().Be(persisted.Version);
    }

    [Fact]
    public async Task UpdateAsync_WhenApplicationIsUpdatedAfterVersionCheck_ShouldThrowConcurrencyConflictException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var originalVersion = application.Version;

        await context.SeedAsync(user, company, application);

        await using var race = database.CreateRace(
            CreateService,
            async ct =>
            {
                var current = await context.JobApplications.SingleAsync(a => a.Id == application.Id, ct);
                current.JobTitle = "Changed by another request";
                current.Version = Guid.NewGuid();
                await context.SaveChangesAsync(ct);
            });

        var command = JobApplicationCommands.UpdateFor(application) with
        {
            JobTitle = "Failed request", Version = originalVersion
        };

        var exception = await race.ActAsync(service => service.UpdateAsync(application.Id, command, user.Id));

        exception.Should().BeOfType<ConcurrencyConflictException>();

        var persistedApplication = await context.JobApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == application.Id);

        persistedApplication.Should().NotBeNull();
        persistedApplication.JobTitle.Should().Be("Changed by another request");
    }

    [Fact]
    public async Task ChangeStatusAsync_WithAllowedTransition_PersistsChangeAndOneHistoryRow()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, status: ApplicationStatus.Interested);
        application.UpdatedAtUtc = TestTime.NowUtc.AddDays(-1);

        await context.SeedAsync(user, company, application);

        var originalVersion = application.Version;

        var command = JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Applied) with
        {
            Note = "Sent CV via LinkedIn"
        };

        var service = CreateService(context);

        var result = await service.ChangeStatusAsync(application.Id, command, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Applied);
        persisted.Version.Should().NotBe(originalVersion);
        persisted.UpdatedAtUtc.Should().Be(TestTime.NowUtc);

        result.Version.Should().Be(persisted.Version);

        var history = await context.ApplicationStatusHistories
            .AsNoTracking()
            .Where(h => h.JobApplicationId == application.Id)
            .ToListAsync();

        history.Should().ContainSingle();

        var entry = history[0];
        entry.FromStatus.Should().Be(ApplicationStatus.Interested);
        entry.ToStatus.Should().Be(ApplicationStatus.Applied);
        entry.ChangedAtUtc.Should().Be(TestTime.NowUtc);
        entry.Note.Should().Be("Sent CV via LinkedIn");
    }

    [Theory]
    [InlineData(true, true, "supplied")]
    [InlineData(true, false, "stored")]
    [InlineData(false, false, "today")]
    public async Task ChangeStatusAsync_WhenAppliedOnRequired_UsesSuppliedThenStoredThenToday(bool hasStored,
        bool hasSupplied, string expected)
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, status: ApplicationStatus.Interested,
            appliedOn: hasStored ? StoredDate : null);

        await context.SeedAsync(user, company, application);

        var command = JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Applied) with
        {
            AppliedOn = hasSupplied ? SuppliedDate : null
        };

        await CreateService(context).ChangeStatusAsync(application.Id, command, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        var expectedDate = expected switch
        {
            "supplied" => SuppliedDate,
            "stored" => StoredDate,
            _ => TestTime.Today
        };

        persisted.AppliedOn.Should().Be(expectedDate);
    }

    [Fact]
    public async Task ChangeStatusAsync_ToWithdrawn_LeavesAppliedOnUnchanged()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, status: ApplicationStatus.Applied,
            appliedOn: TestTime.Today.AddDays(-1));

        var originalAppliedOn = application.AppliedOn;

        await context.SeedAsync(user, company, application);

        var command = JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Withdrawn, TestTime.Today);

        await CreateService(context).ChangeStatusAsync(application.Id, command, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        persisted.AppliedOn.Should().Be(originalAppliedOn);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Withdrawn);
    }

    [Fact]
    public async Task ChangeStatusAsync_WithInvalidTransition_ThrowsAndLeavesRowUnchanged()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, status: ApplicationStatus.Interested);

        var originalVersion = application.Version;

        await context.SeedAsync(user, company, application);

        var command = JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Accepted);

        var service = CreateService(context);

        var act = () => service.ChangeStatusAsync(application.Id, command, user.Id);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>();

        var persisted = await context.JobApplications
            .AsNoTracking()
            .Include(a => a.StatusHistory)
            .SingleAsync(a => a.Id == application.Id);

        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);
        persisted.Version.Should().Be(originalVersion);
        persisted.StatusHistory.Should().BeEmpty();
    }

    [Fact]
    public async Task ChangeStatusAsync_WithStaleVersion_ThrowsAndLeavesRowUnchanged()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id);
        var originalVersion = application.Version;
        var originalAppliedOn = application.AppliedOn;

        await context.SeedAsync(user, company, application);

        var command =
            JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Applied, TestTime.Today.AddDays(-1))
                with
                {
                    Version = Guid.NewGuid()
                };

        var service = CreateService(context);

        var act = () => service.ChangeStatusAsync(application.Id, command, user.Id);
        await act.Should().ThrowAsync<ConcurrencyConflictException>();

        var persisted = await context.JobApplications
            .AsNoTracking()
            .Include(a => a.StatusHistory)
            .SingleAsync(a => a.Id == application.Id);

        persisted.Version.Should().Be(originalVersion);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);
        persisted.AppliedOn.Should().Be(originalAppliedOn);
        persisted.StatusHistory.Should().BeEmpty();
    }

    [Fact]
    public async Task ChangeStatusAsync_ToSameStatus_ReturnsUnchangedWithoutSaving()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var application = TestJobApplication.Create(user.Id, company.Id, status: ApplicationStatus.Applied,
            appliedOn: TestTime.Today.AddDays(-1));
        application.UpdatedAtUtc = TestTime.NowUtc.AddDays(-1);

        var originalUpdatedAt = application.UpdatedAtUtc;
        var originalVersion = application.Version;

        await context.SeedAsync(user, company, application);

        var command =
            JobApplicationCommands.ChangeStatusFor(application, ApplicationStatus.Applied,
                TestTime.Today.AddDays(-1));

        await CreateService(context).ChangeStatusAsync(application.Id, command, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .Include(a => a.StatusHistory)
            .SingleAsync(a => a.Id == application.Id);

        persisted.Version.Should().Be(originalVersion);
        persisted.UpdatedAtUtc.Should().Be(originalUpdatedAt);
        persisted.StatusHistory.Should().BeEmpty();
    }

    [Fact]
    public async Task GetStatusHistoryAsync_ReturnsEntriesInChronologicalOrder()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);

        await context.SeedAsync(user, company);

        var service = CreateService(context);

        var created = await service.CreateAsync(JobApplicationCommands.ValidCreate(company.Id), user.Id);

        _time.Provider.Advance(TimeSpan.FromMinutes(1));

        var applied = await service.ChangeStatusAsync(created.Id,
            new ChangeJobApplicationStatusCommand(ApplicationStatus.Applied, created.Version, AppliedOn: null,
                Note: null), user.Id);

        _time.Provider.Advance(TimeSpan.FromMinutes(1));

        await service.ChangeStatusAsync(created.Id,
            new ChangeJobApplicationStatusCommand(ApplicationStatus.Interviewing, applied.Version, AppliedOn: null,
                Note: null), user.Id);

        var history = await service.GetStatusHistoryAsync(created.Id, user.Id);

        history.Should().NotBeNull();
        history.Select(h => h.ToStatus).Should().Equal(ApplicationStatus.Interested, ApplicationStatus.Applied,
            ApplicationStatus.Interviewing);
    }

    [Fact]
    public async Task GetBoardAsync_ExcludesArchivedApplications()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        var activeApplication = TestJobApplication.Create(user.Id, company.Id, isArchived: false);
        var archivedApplication = TestJobApplication.Create(user.Id, company.Id, isArchived: true);
        
        await context.SeedAsync(user, company,  activeApplication, archivedApplication);

        var applications = await context.JobApplications
            .AsNoTracking()
            .ToListAsync();

        applications.Select(a => (a.Id, a.IsArchived)).Should().BeEquivalentTo(
        [
            (activeApplication.Id, false),
            (archivedApplication.Id, true)
        ]);

        var board = await CreateService(context).GetBoardAsync(user.Id);
        
        board.Select(c => c.Id).Should().Equal(activeApplication.Id);
    }

    [Fact]
    public async Task GetBoardAsync_WhenApplicationsBelongToAnotherUser_ExcludesThem()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user = TestUser.Create();
        var otherUser = TestUser.Create("other@example.com");
        var usersCompany = TestCompany.Create(user.Id);
        var otherUsersCompany = TestCompany.Create(otherUser.Id);
        var usersApplication = TestJobApplication.Create(user.Id, usersCompany.Id);
        var otherUsersApplication = TestJobApplication.Create(otherUser.Id, otherUsersCompany.Id, isArchived: false);

        await context.SeedAsync(user, otherUser, usersCompany, otherUsersCompany, usersApplication, otherUsersApplication);
        
        var board = await CreateService(context).GetBoardAsync(user.Id);

        board.Select(c => c.Id).Should().Equal(usersApplication.Id);
    }

    [Fact]
    public async Task GetBoardAsync_OrdersByUpdatedAtUtcDescending()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user = TestUser.Create();
        var company = TestCompany.Create(user.Id);
        
        var oldest = TestJobApplication.Create(user.Id, company.Id);
        oldest.UpdatedAtUtc = TestTime.NowUtc.AddDays(-2);
        
        var newest = TestJobApplication.Create(user.Id, company.Id);
        newest.UpdatedAtUtc = TestTime.NowUtc;
        
        var middle = TestJobApplication.Create(user.Id, company.Id);
        middle.UpdatedAtUtc = TestTime.NowUtc.AddDays(-1);
        
        await context.SeedAsync(user, company, oldest, newest, middle);
        
        var board = await CreateService(context).GetBoardAsync(user.Id);
        
        board.Select(c => c.Id).Should().Equal(newest.Id, middle.Id, oldest.Id);
    }

    private static List<JobApplication> CreateApplications(
        string userId,
        Guid companyId,
        string titlePrefix,
        int count,
        bool isArchived = false)
    {
        var now = DateTime.UtcNow;

        return Enumerable.Range(1, count)
            .Select(i =>
            {
                var application = TestJobApplication.Create(
                    userId, companyId, $"{titlePrefix} {i:D2}", isArchived: isArchived);

                application.UpdatedAtUtc = now.AddMinutes(i);
                return application;
            })
            .ToList();
    }
}