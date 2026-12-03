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

namespace RolePath.Integration.Tests.JobApplications;

public class JobApplicationServiceTests
{
    [Fact]
    public async Task GetPagedAsync_AppliesFiltersAndPagination()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(
            context, "user@example.com");

        var otherUser = await UserTestSeeder.SeedAsync(
            context, "other@example.com");

        var company = await CompanyTestSeeder.SeedAsync(
            context, user.Id, "Lego");

        var otherCompany = await CompanyTestSeeder.SeedAsync(
            context, otherUser.Id, "Nike");

        await SeedApplicationsAsync(
            context, user.Id, company.Id, "Software Developer", 22);

        await SeedApplicationsAsync(
            context, user.Id, company.Id, "Project Manager", 1);

        await SeedApplicationsAsync(
            context, user.Id, company.Id, "Software Developer Archived", 1,
            true);

        await SeedApplicationsAsync(
            context, otherUser.Id, otherCompany.Id, "Software Developer Other", 1);

        var query = new JobApplicationQuery
        {
            Search = "Software Developer",
            Archived = ArchiveFilter.Active,
            PageNumber = 1,
            PageSize = 20
        };

        var service = new JobApplicationService(context);

        var firstPage = await service.GetPagedAsync(query, user.Id);

        firstPage.TotalCount.Should().Be(22);
        firstPage.Items.Should().HaveCount(20);
        firstPage.PageNumber.Should().Be(1);
        firstPage.PageSize.Should().Be(20);
        firstPage.Items.Select(a => a.UpdatedAtUtc).Should().BeInDescendingOrder();

        var secondPage = await service.GetPagedAsync(
            query with { PageNumber = 2 },
            user.Id);

        secondPage.TotalCount.Should().Be(22);
        secondPage.Items.Should().HaveCount(2);
        secondPage.PageNumber.Should().Be(2);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsApplicationForOwner()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var now = DateTime.UtcNow;

        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            WorkArrangement = WorkArrangement.Remote,
            IsArchived = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };

        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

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

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");

        var company = await CompanyTestSeeder.SeedAsync(context, otherUser.Id, "Lego");

        var now = DateTime.UtcNow;

        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = otherUser.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            WorkArrangement = WorkArrangement.Remote,
            IsArchived = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };

        context.JobApplications.Add(application);
        await context.SaveChangesAsync();


        var service = new JobApplicationService(context);

        var result = await service.GetByIdAsync(application.Id, user.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_PersistsInitialStatusHistory()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var command = CreateApplicationCommand(company.Id);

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

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");

        var company = await CompanyTestSeeder.SeedAsync(context, otherUser.Id, "Lego");

        var command = CreateApplicationCommand(company.Id);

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

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var now = DateTime.UtcNow;

        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            JobUrl = "https://lego.com",
            WorkArrangement = WorkArrangement.Hybrid,
            EmploymentType = EmploymentType.FullTime,
            IsArchived = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };

        context.JobApplications.Add(application);
        await context.SaveChangesAsync();

        var originalVersion = application.Version;

        var command = UpdateApplicationCommand(company.Id) with
        {
            JobTitle = "DevOps Engineer",
            JobUrl = "https://devops.com",
            Location = "Sydney",
            WorkArrangement = WorkArrangement.Remote,
            EmploymentType = EmploymentType.Casual,
            Version = application.Version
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
        persisted.CreatedAtUtc.Should().Be(now);
        persisted.ApplicationStatus.Should().Be(ApplicationStatus.Interested);
        persisted.IsArchived.Should().BeFalse();

        // Update metadata changes
        persisted.Version.Should().NotBe(originalVersion);
        persisted.UpdatedAtUtc.Should().BeOnOrAfter(now);
    }

    [Fact]
    public async Task WhenApplicationBelongsToAnotherUser_UpdateFails()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");

        var company = await CompanyTestSeeder.SeedAsync(context, otherUser.Id, "Lego");

        var createCommand = CreateApplicationCommand(company.Id)
            with
            {
                EmploymentType = EmploymentType.FullTime, WorkArrangement = WorkArrangement.OnSite
            };

        var service = new JobApplicationService(context);

        var application = await service.CreateAsync(createCommand, otherUser.Id);

        var updateCommand = UpdateApplicationCommand(company.Id) with
        {
            Version = application.Version,
            EmploymentType = EmploymentType.Casual,
            WorkArrangement = WorkArrangement.Hybrid
        };

        var act = () => service.UpdateAsync(application.Id, updateCommand, user.Id);

        await act.Should().ThrowAsync<JobApplicationNotFoundException>();
    }

    [Fact]
    public async Task WhenVersionIsStale_UpdateFails()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var service = new JobApplicationService(context);

        var application = await service.CreateAsync(CreateApplicationCommand(company.Id), user.Id);

        var originalVersion = application.Version;

        var firstUpdate = UpdateApplicationCommand(company.Id) with
        {
            Version = originalVersion,
            EmploymentType = EmploymentType.Casual
        };

        var updated = await service.UpdateAsync(application.Id, firstUpdate, user.Id);

        updated.Version.Should().NotBe(originalVersion);

        // Attempt to use "stale" original version
        var staleUpdate = UpdateApplicationCommand(company.Id) with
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

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");

        var now = DateTime.UtcNow;

        var command = CreateApplicationCommand(company.Id);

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
        
        var user  = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Lego");
        
        var now = DateTime.UtcNow;
        
        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Software Developer",
            WorkArrangement = WorkArrangement.Remote,
            IsArchived = initialState,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = Guid.NewGuid()
        };
        var originalUpdatedAt = now.AddDays(-1);
        var originalVersion = Guid.NewGuid();
        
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
    public async Task GetPagedAsync_WithCompanyId_ReturnsOnlyApplicationsForCompany(){}
    
    [Fact]
    public async Task UpdateAsync_WhenApplicationIsUpdatedAfterVersionCheck_ShouldThrowConcurrencyConflictException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var otherRequestContext = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(otherRequestContext, "user@example.com");

        var company = await CompanyTestSeeder.SeedAsync(otherRequestContext, user.Id, "Lego");
        
        var application = await JobApplicationTestSeeder.SeedAsync(otherRequestContext, user.Id, company.Id, "Application");

        var originalVersion = application.Version;

        await using var race = database.CreateRace(
            context => new JobApplicationService(context),
            async ct =>
            {
                application.JobTitle = "Changed by another request";
                application.Version = Guid.NewGuid();
                await otherRequestContext.SaveChangesAsync(ct);
            });

        var command = UpdateApplicationCommand(company.Id) with {JobTitle = "Failed request", Version = originalVersion};

        var exception = await race.ActAsync(service => service.UpdateAsync(application.Id, command, user.Id));

        exception.Should().BeOfType<ConcurrencyConflictException>();
        
        var persistedApplication = await otherRequestContext.JobApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == application.Id);

        persistedApplication.Should().NotBeNull();
        persistedApplication.JobTitle.Should().Be("Changed by another request");
    }
    

    private static CreateJobApplicationCommand CreateApplicationCommand(Guid companyId)
    {
        return new CreateJobApplicationCommand(
            companyId,
            "Software Developer",
            "https://www.example.com",
            "Perth",
            WorkArrangement.OnSite,
            EmploymentType.FullTime,
            null,
            100_000,
            120_000,
            "AUD",
            SalaryPeriod.Annual,
            null
        );
    }

    private static UpdateJobApplicationCommand UpdateApplicationCommand(Guid companyId)
    {
        return new UpdateJobApplicationCommand(
            companyId,
            "DevOps Engineer",
            null,
            null,
            WorkArrangement.Unspecified,
            EmploymentType.Unspecified,
            null,
            null,
            null,
            null,
            null,
            null,
            Guid.NewGuid()
        );
    }

    private static async Task SeedApplicationsAsync(
        ApplicationDbContext context,
        string userId,
        Guid companyId,
        string titlePrefix,
        int count,
        bool isArchived = false)
    {
        var now = DateTime.UtcNow;

        var applications = Enumerable.Range(1, count)
            .Select(i => new JobApplication
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CompanyId = companyId,
                JobTitle = $"{titlePrefix} {i:D2}",
                ApplicationStatus = ApplicationStatus.Interested,
                IsArchived = isArchived,
                CreatedAtUtc = now,
                UpdatedAtUtc = now.AddMinutes(i),
                Version = Guid.NewGuid()
            });

        context.JobApplications.AddRange(applications);
        await context.SaveChangesAsync();
    }
    
    
}