using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.ApiClients.FollowUps;

public interface IFollowUpApiClient
{
    Task<IReadOnlyList<FollowUpResponse>> GetForApplicationAsync(Guid applicationId,
        CancellationToken ct = default);

    Task<FollowUpResponse> CreateAsync(Guid applicationId, CreateFollowUpCommand command,
        CancellationToken ct = default);

    Task<FollowUpResponse> UpdateAsync(Guid applicationId, Guid id, UpdateFollowUpCommand command,
        CancellationToken ct = default);

    Task DeleteAsync(Guid applicationId, Guid id, CancellationToken ct = default);

    Task<FollowUpResponse> CompleteAsync(Guid applicationId, Guid id, CancellationToken ct = default);

    Task<FollowUpResponse> ReopenAsync(Guid applicationId, Guid id, CancellationToken ct = default);

    Task<OutstandingFollowUpsResponse> GetOutstandingFollowUpsAsync(CancellationToken ct = default);
}