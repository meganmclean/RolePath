using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;

namespace RolePath.Application.JobApplications;

public interface IJobApplicationService
{
    Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery queryRequest, string userId,
        CancellationToken ct = default);

    Task<JobApplicationResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default);

    Task<IReadOnlyList<StatusHistoryEntryResponse>?> GetStatusHistoryAsync(Guid id, string userId,
        CancellationToken ct = default);

    Task<IReadOnlyList<BoardCardResponse>> GetBoardAsync(string userId, CancellationToken ct = default);
    
    Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command, string userId,
        CancellationToken ct = default);

    Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command, string userId,
        CancellationToken ct = default);

    Task DeleteAsync(Guid id, string userId, CancellationToken ct = default);

    Task<JobApplicationResponse> ArchiveAsync(Guid id, string userId, CancellationToken ct = default);

    Task<JobApplicationResponse> RestoreAsync(Guid id, string userId, CancellationToken ct = default);

    Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command, string userId,
        CancellationToken ct = default);
}