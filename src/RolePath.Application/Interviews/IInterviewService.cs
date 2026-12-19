using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;

namespace RolePath.Application.Interviews;

public interface IInterviewService
{
    Task<IReadOnlyList<InterviewResponse>> GetForApplicationAsync(Guid applicationId, string userId, CancellationToken ct = default);
    Task<InterviewResponse> GetByIdAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);
    Task<InterviewResponse> CreateAsync(Guid applicationId, CreateInterviewCommand command, string userId, CancellationToken ct = default);
    Task<InterviewResponse> UpdateAsync(Guid applicationId, Guid id, UpdateInterviewCommand command, string userId, CancellationToken ct = default);
    Task DeleteAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default);
}