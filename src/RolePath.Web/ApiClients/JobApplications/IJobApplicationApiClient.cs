using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;

namespace RolePath.Web.ApiClients.JobApplications;

public interface IJobApplicationApiClient
{
    Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query, CancellationToken ct = default);

    Task<JobApplicationResponse> GetByIdAsync(Guid id, CancellationToken ct = default);
    
    Task<IReadOnlyList<StatusHistoryEntryResponse>> GetStatusHistoryAsync(Guid id, CancellationToken ct = default);
    
    Task<IReadOnlyList<BoardCardResponse>> GetBoardAsync(Guid id, CancellationToken ct = default);

    Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, CancellationToken ct = default);

    Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command,
        CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);

    Task<JobApplicationResponse> ArchiveAsync(Guid id, CancellationToken ct = default);

    Task<JobApplicationResponse> RestoreAsync(Guid id, CancellationToken ct = default);

    Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command,
        CancellationToken ct = default);

    
}