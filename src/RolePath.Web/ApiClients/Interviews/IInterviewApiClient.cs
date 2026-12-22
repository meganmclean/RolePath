using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;

namespace RolePath.Web.ApiClients.Interviews;

public interface IInterviewApiClient
{
    Task<IReadOnlyList<InterviewResponse>> GetForApplicationAsync(Guid applicationId, CancellationToken ct = default);

    Task<InterviewResponse> CreateAsync(Guid applicationId, CreateInterviewCommand command, CancellationToken ct = default);

    Task<InterviewResponse> UpdateAsync(Guid applicationId, Guid id, UpdateInterviewCommand command, CancellationToken ct = default);

    Task DeleteAsync(Guid applicationId, Guid id, CancellationToken ct = default);
}