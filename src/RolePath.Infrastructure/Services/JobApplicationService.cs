using Microsoft.EntityFrameworkCore;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.Common.Pagination;
using RolePath.Application.Common.Time;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.JobApplications;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;
using RolePath.Infrastructure.Mappings;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Infrastructure.Services;

public class JobApplicationService : IJobApplicationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IUserClock _clock;

    public JobApplicationService(ApplicationDbContext dbContext, TimeProvider timeProvider, IUserClock clock)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _clock = clock;
    }

    public async Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query, string userId,
        CancellationToken ct = default)
    {
        var applications = _dbContext.JobApplications
            .AsNoTracking()
            .Where(a => a.UserId == userId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();

            applications = applications.Where(a => a.JobTitle.ToLower().Contains(search)
                                                   || a.Company.Name.ToLower().Contains(search));
        }

        if (query.CompanyId is { } companyId)
            applications = applications.Where(a => a.CompanyId == companyId);

        if (query.Statuses is { Count: > 0 })
        {
            var statuses = query.Statuses.ToArray();
            applications = applications.Where(a => statuses.Contains(a.ApplicationStatus));
        }

        applications = query.Archived switch
        {
            ArchiveFilter.Active => applications.Where(a => !a.IsArchived),
            ArchiveFilter.Archived => applications.Where(a => a.IsArchived),
            _ => applications
        };

        var totalCount = await applications.CountAsync(ct);

        var items = await
            ApplySorting(applications, query)
                .ThenBy(a => a.Id)
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ProjectToResponse()
                .ToListAsync(ct);

        return new PagedResult<JobApplicationResponse>(items, query.PageNumber, query.PageSize, totalCount);
    }

    public async Task<JobApplicationResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default)
    {
        return await _dbContext.JobApplications
            .AsNoTracking()
            .Where(c => c.Id == id && c.UserId == userId)
            .ProjectToResponse()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<StatusHistoryEntryResponse>?> GetStatusHistoryAsync(Guid id, string userId,
        CancellationToken ct = default)
    {
        var isOwned = await _dbContext.JobApplications
            .AnyAsync(a => a.Id == id && a.UserId == userId, ct);

        if (!isOwned)
            return null;

        return await _dbContext.ApplicationStatusHistories
            .AsNoTracking()
            .Where(h => h.JobApplicationId == id)
            .OrderBy(h => h.ChangedAtUtc)
            .ThenBy(h => h.Id)
            .Select(h => new StatusHistoryEntryResponse(h.Id, h.FromStatus, h.ToStatus, h.ChangedAtUtc, h.Note))
            .ToListAsync(ct);
    }
    
    public async Task<IReadOnlyList<BoardCardResponse>> GetBoardAsync(string userId, CancellationToken ct = default)
    {
        return await _dbContext.JobApplications
            .AsNoTracking()
            .Where(a => a.UserId == userId && !a.IsArchived)
            .OrderByDescending(a => a.UpdatedAtUtc)
            .ThenBy(a => a.Id)
            .ProjectToBoardCard()
            .ToListAsync(ct);
    }

    public async Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, string userId,
        CancellationToken ct = default)
    {
        var company = await GetOwnedCompanyOrThrowAsync(command.CompanyId, userId, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var application = JobApplicationMapper.CreateCommandToEntity(command);

        application.Id = Guid.NewGuid();
        application.UserId = userId;
        application.Company = company;
        application.ApplicationStatus = ApplicationStatus.Interested;
        application.CreatedAtUtc = now;
        application.UpdatedAtUtc = now;
        application.Version = Guid.NewGuid();

        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.CreateVersion7(),
            JobApplicationId = application.Id,
            FromStatus = null,
            ToStatus = ApplicationStatus.Interested,
            ChangedAtUtc = now
        });

        _dbContext.JobApplications.Add(application);

        await _dbContext.SaveChangesAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command, string userId,
        CancellationToken ct = default)
    {
        var application = await GetOwnedApplicationOrThrowAsync(id, userId, ct);

        EnsureVersion(application, command.Version);

        if (JobApplicationDateRules.RequiresAppliedOn(application.ApplicationStatus) && command.AppliedOn is null)
            throw new AppliedOnRequiredException();

        if (application.ApplicationStatus == ApplicationStatus.Withdrawn
            && application.AppliedOn.HasValue
            && command.AppliedOn is null)
            throw new AppliedOnCannotBeRemovedException();

        var company = await GetOwnedCompanyOrThrowAsync(command.CompanyId, userId, ct);

        JobApplicationMapper.ApplyUpdate(command, application);

        application.Company = company;
        application.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        application.Version = Guid.NewGuid();

        await SaveChangesOrThrowConflictAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var application = await GetOwnedApplicationOrThrowAsync(id, userId, ct);

        _dbContext.JobApplications.Remove(application);

        await SaveChangesOrThrowConflictAsync(ct);
    }

    public async Task<JobApplicationResponse> ArchiveAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var application = await GetOwnedApplicationOrThrowAsync(id, userId, ct);

        if (application.IsArchived)
            return JobApplicationMapper.ToResponse(application);

        application.IsArchived = true;
        application.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        application.Version = Guid.NewGuid();

        await SaveChangesOrThrowConflictAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> RestoreAsync(Guid id, string userId,
        CancellationToken ct = default)
    {
        var application = await GetOwnedApplicationOrThrowAsync(id, userId, ct);

        if (!application.IsArchived)
            return JobApplicationMapper.ToResponse(application);

        application.IsArchived = false;
        application.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        application.Version = Guid.NewGuid();

        await SaveChangesOrThrowConflictAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command,
        string userId, CancellationToken ct = default)
    {
        var application = await GetOwnedApplicationOrThrowAsync(id, userId, ct);

        EnsureVersion(application, command.Version);

        var fromStatus = application.ApplicationStatus;

        if (fromStatus == command.Status)
            return JobApplicationMapper.ToResponse(application);

        if (!ApplicationStatusTransitions.CanTransition(fromStatus, command.Status))
            throw new InvalidStatusTransitionException(fromStatus, command.Status);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (JobApplicationDateRules.RequiresAppliedOn(command.Status))
            application.AppliedOn = command.AppliedOn ?? application.AppliedOn ?? _clock.Today;

        application.ApplicationStatus = command.Status;
        application.Version = Guid.NewGuid();
        application.UpdatedAtUtc = now;

        _dbContext.ApplicationStatusHistories.Add(new ApplicationStatusHistory
        {
            Id = Guid.CreateVersion7(),
            JobApplicationId = application.Id,
            FromStatus = fromStatus,
            ToStatus = command.Status,
            ChangedAtUtc = now,
            Note = command.Note
        });

        await SaveChangesOrThrowConflictAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    private static void EnsureVersion(JobApplication application, Guid expectedVersion)
    {
        if (application.Version != expectedVersion)
            throw new ConcurrencyConflictException();
    }

    private async Task SaveChangesOrThrowConflictAsync(CancellationToken ct)
    {
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }

    private async Task<JobApplication> GetOwnedApplicationOrThrowAsync(Guid id, string userId, CancellationToken ct)
    {
        return await _dbContext.JobApplications
                   .Include(a => a.Company)
                   .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct)
               ?? throw new JobApplicationNotFoundException();
    }

    private async Task<Company> GetOwnedCompanyOrThrowAsync(Guid companyId, string userId, CancellationToken ct)
    {
        return await _dbContext.Companies
                   .FirstOrDefaultAsync(c => c.Id == companyId && c.UserId == userId, ct)
               ?? throw new CompanyNotFoundException();
    }

    private static IOrderedQueryable<JobApplication> ApplySorting(IQueryable<JobApplication> applications,
        JobApplicationQuery query)
    {
        return (query.SortBy, query.Descending) switch
        {
            (JobApplicationSortBy.AppliedOn, true) =>
                applications.OrderByDescending(a => a.AppliedOn),
            (JobApplicationSortBy.AppliedOn, false) =>
                applications.OrderBy(a => a.AppliedOn),
            (JobApplicationSortBy.CompanyName, true) =>
                applications.OrderByDescending(a => a.Company.Name),
            (JobApplicationSortBy.CompanyName, false) =>
                applications.OrderBy(a => a.Company.Name),
            (JobApplicationSortBy.JobTitle, true) =>
                applications.OrderByDescending(a => a.JobTitle),
            (JobApplicationSortBy.JobTitle, false) =>
                applications.OrderBy(a => a.JobTitle),
            (_, true) =>
                applications.OrderByDescending(a => a.UpdatedAtUtc),
            (_, false) =>
                applications.OrderBy(a => a.UpdatedAtUtc)
        };
    }
}