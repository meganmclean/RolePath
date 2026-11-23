using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.JobApplications;
using RolePath.Application.JobApplications.Commands;
using RolePath.Domain.Entities;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Infrastructure.Services;

public class JobApplicationService : IJobApplicationService
{
    private readonly ApplicationDbContext _dbContext;

    public JobApplicationService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query, string userId, CancellationToken ct = default)
    {
        var applications = _dbContext.JobApplications
            .AsNoTracking()
            .Where(a => a.UserId == userId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            
            applications = applications.Where(a => a.JobTitle.Contains(search) 
                                                   || a.Company.Name.Contains(search));
        }
        
        if (query.Status.HasValue) 
            applications = applications.Where(a => a.ApplicationStatus == query.Status.Value);

        if (query.IsArchived.HasValue) 
            applications = applications.Where(a => a.IsArchived == query.IsArchived.Value);
        
        var totalCount = await applications.CountAsync(ct);
        
        var items = await 
            ApplySorting(applications, query)
                .ThenBy(a => a.Id)
            .Skip((query.pageNumber - 1) * query.pageSize)
            .Take(query.pageSize)
            .Select(ToResponse)
            .ToListAsync(ct);

        return new PagedResult<JobApplicationResponse>(items, query.pageNumber, query.pageSize, totalCount);
    }

    public async Task<JobApplicationResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse> ReopenAsync(Guid id, ReopenApplicationCommand command, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse?> ArchiveAsync(Guid id, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse?> RestoreFromArchiveAsync(Guid id, string userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command, string userId,
        CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    private static readonly Expression<Func<JobApplication, JobApplicationResponse>>
        ToResponse = a => new JobApplicationResponse(
            a.Id,
            a.CompanyId,
            a.Company.Name,
            a.JobTitle,
            a.JobUrl,
            a.Location,
            a.WorkArrangement,
            a.EmploymentType,
            a.ApplicationStatus,
            a.AppliedOn,
            a.SalaryMin,
            a.SalaryMax,
            a.SalaryCurrency,
            a.SalaryPeriod,
            a.Notes,
            a.IsArchived,
            a.CreatedAtUtc,
            a.UpdatedAtUtc,
            a.Version);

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