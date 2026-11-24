using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;

namespace RolePath.Application.JobApplications;

public interface IJobApplicationService
{
    Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query, string userId,
        CancellationToken ct = default);

    Task<JobApplicationResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default); 
    
    Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command, string userId, CancellationToken ct = default);
    
    Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse> ReopenAsync(Guid id, ReopenApplicationCommand command, string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse?> ArchiveAsync(Guid id, string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse?> RestoreFromArchiveAsync(Guid id, string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command, string userId, CancellationToken ct = default);
    
    // Task<IReadOnlyList<JobApplicationStatusHistoryResponse>> GetStatusHistoryAsync(Guid id, string userId, CancellationToken ct = default);
}