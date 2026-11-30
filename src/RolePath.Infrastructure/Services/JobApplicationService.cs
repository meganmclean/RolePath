using Microsoft.EntityFrameworkCore;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Application.JobApplications.Rules;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Mappings;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Infrastructure.Services;

public class JobApplicationService : IJobApplicationService
{
    private readonly ApplicationDbContext _dbContext;

    public JobApplicationService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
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

    public async Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, string userId,
        CancellationToken ct = default)
    {
        var company = await GetOwnedCompanyAsync(command.CompanyId, userId, ct);

        var now = DateTime.UtcNow;

        var application = JobApplicationMapper.CreateCommandToEntity(command);

        application.Id = Guid.NewGuid();
        application.UserId = userId;
        application.Company = company!;
        application.ApplicationStatus = ApplicationStatus.Interested;
        application.CreatedAtUtc = now;
        application.UpdatedAtUtc = now;
        application.Version = Guid.NewGuid();

        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            JobApplicationId = application.Id,
            FromStatus = null,
            ToStatus = ApplicationStatus.Interested,
            ChangedAtUtc = now
        });

        _dbContext.JobApplications.Add(application);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command, string userId,
        CancellationToken ct = default)
    {
        var application = await _dbContext.JobApplications
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);

        if (application is null)
            throw new JobApplicationNotFoundException();

        if (application.Version != command.Version)
            throw new ConcurrencyConflictException();

        var company = await GetOwnedCompanyAsync(command.CompanyId, userId, ct);

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (!JobApplicationDateRules.IsValidAppliedOn(application.ApplicationStatus, command.AppliedOn, today))
            throw new InvalidJobApplicationException(
                "An application date is required and cannot be in the future.");

        if (application.ApplicationStatus == ApplicationStatus.Withdrawn && application.AppliedOn.HasValue &&
            !command.AppliedOn.HasValue)
            throw new InvalidJobApplicationException(
                "The application date cannot be removed from a withdrawn application that was previously submitted.");

        JobApplicationMapper.ApplyUpdate(command, application);

        application.Company = company!;
        application.UpdatedAtUtc = DateTime.UtcNow;
        application.Version = Guid.NewGuid();

        await _dbContext.SaveChangesAsync(ct);

        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var application = await _dbContext.JobApplications
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);

        if (application is null)
            return false;

        _dbContext.JobApplications.Remove(application);

        await _dbContext.SaveChangesAsync(ct);
        return true;
    }

    public async Task<JobApplicationResponse> ReopenAsync(Guid id, ReopenApplicationCommand command, string userId,
        CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse> ArchiveAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var application = await _dbContext.JobApplications
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        
        if (application is null)
            throw new JobApplicationNotFoundException();

        if (application.IsArchived)
            return JobApplicationMapper.ToResponse(application);
        
        application.IsArchived = true;
        application.UpdatedAtUtc = DateTime.UtcNow;
        application.Version = Guid.NewGuid();

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException )
        {
            throw new ConcurrencyConflictException();
        }
        
        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> RestoreAsync(Guid id, string userId,
        CancellationToken ct = default)
    {
        var application = await _dbContext.JobApplications
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        
        if(application is null)
            throw new JobApplicationNotFoundException();
        
        if(!application.IsArchived)
            return JobApplicationMapper.ToResponse(application);
        
        application.IsArchived = false;
        application.UpdatedAtUtc = DateTime.UtcNow;
        application.Version = Guid.NewGuid();
        
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException )
        {
            throw new ConcurrencyConflictException();
        }
        
        return JobApplicationMapper.ToResponse(application);
    }

    public async Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command,
        string userId,
        CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    private async Task<Company?> GetOwnedCompanyAsync(Guid companyId, string userId, CancellationToken ct)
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