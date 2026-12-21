using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Application.FollowUps;

public interface IFollowUpService
{
    Task<IReadOnlyList<FollowUpResponse>> GetForApplicationAsync(Guid applicationId, string userId, CancellationToken ct = default);

    Task<FollowUpResponse> GetByIdAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);

    Task<FollowUpResponse> CreateAsync(Guid applicationId, CreateFollowUpCommand command, string userId, CancellationToken ct = default);

    Task<FollowUpResponse> UpdateAsync(Guid applicationId, Guid id, UpdateFollowUpCommand command, string userId, CancellationToken ct = default);

    Task DeleteAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);

    Task<FollowUpResponse> CompleteAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);

    Task<FollowUpResponse> ReopenAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);

    Task<OutstandingFollowUpsResponse> GetOutstandingAsync(string userId, CancellationToken ct = default);
}