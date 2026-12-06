using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Application.JobApplications.Queries;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Services;
using RolePath.Integration.Tests.Infrastructure;
using RolePath.Tests.Shared.TestData;

namespace RolePath.Integration.Tests.JobApplications;

public class JobApplicationServiceTests
{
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
            .. matching, .. differentTitle, .. archived, .. otherUsers]);
        
        var query = new JobApplicationQuery
        {
            Search = "Software Developer",
            Archived = ArchiveFilter.Active,
            PageNumber = 1,
            PageSize = 20
        };

        var service = new JobApplicationService(context);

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

        var service = new JobApplicationService(context);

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

        var service = new JobApplicationService(context);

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

        var service = new JobApplicationService(context);

        var result = await service.CreateAsync(command, user.Id);

        result.Status.Should().Be(ApplicationStatus.Interested);

        var history = await context.ApplicationStatusHistories
            .SingleAsync(h => h.JobApplicationId == result.Id);

        history.FromStatus.Should().BeNull();
        history.ToStatus.Should().Be(ApplicationStatus.Interested);
        history.ChangedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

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

        var service = new JobApplicationService(context);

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

        await context.SeedAsync(user, company);

        var now = DateTime.UtcNow;
        
        var application = TestJobApplication.Create(user.Id, company.Id);
        application.CreatedAtUtc = now.AddDays(-2);
        application.UpdatedAtUtc = now.AddDays(-1);
        
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        var originalVersion = application.Version;
        var originalCreatedAt = application.CreatedAtUtc;
        var originalUpdatedAt = application.UpdatedAtUtc;
        
        var command = JobApplicationCommands.UpdateFor(application) with
        {
            JobTitle = "DevOps Engineer",
            JobUrl = "https://devops.com",
            Location = "Sydney",
            WorkArrangement = WorkArrangement.Remote,
            EmploymentType = EmploymentType.Casual
        };

        var service = new JobApplicationService(context);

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
        persisted.UpdatedAtUtc.Should().BeAfter(originalUpdatedAt);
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

        var service = new JobApplicationService(context);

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

        await context.SeedAsync(user, company);

        var application = TestJobApplication.Create(user.Id, company.Id);
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        var service = new JobApplicationService(context);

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

        var service = new JobApplicationService(context);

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

        await context.SeedAsync(user, company);

        var application = TestJobApplication.Create(user.Id, company.Id, isArchived: initialState);
        application.UpdatedAtUtc = DateTime.UtcNow.AddDays(-1);
        
        var originalUpdatedAt = application.UpdatedAtUtc;
        var originalVersion = application.Version;

        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        var service = new JobApplicationService(context);

        var result = initialState
            ? await service.RestoreAsync(application.Id, user.Id)
            : await service.ArchiveAsync(application.Id, user.Id);

        var persisted = await context.JobApplications
            .AsNoTracking()
            .SingleAsync(a => a.Id == application.Id);

        persisted.IsArchived.Should().Be(expectedState);
        persisted.Version.Should().NotBe(originalVersion);
        persisted.UpdatedAtUtc.Should().BeAfter(originalUpdatedAt);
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
            ctx => new JobApplicationService(ctx),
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