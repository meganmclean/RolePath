using Microsoft.EntityFrameworkCore;
using RolePath.Application.Interviews;
using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Exceptions;
using RolePath.Application.Interviews.Responses;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Mappings;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Infrastructure.Services;

public class InterviewService : IInterviewService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public InterviewService(ApplicationDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<InterviewResponse>> GetForApplicationAsync(Guid applicationId, string userId,
        CancellationToken ct = default)
    {
        await EnsureApplicationOwnedAsync(applicationId, userId, ct);

        return await _dbContext.Interviews
            .AsNoTracking()
            .Where(i => i.JobApplicationId == applicationId)
            .OrderBy(i => i.ScheduledStartUtc)
            .ThenBy(i => i.CreatedAtUtc)
            .ProjectToResponse()
            .ToListAsync(ct);
    }

    public async Task<InterviewResponse> GetByIdAsync(Guid applicationId, Guid id, string userId,
        CancellationToken ct = default)
    {
        await EnsureApplicationOwnedAsync(applicationId, userId, ct);

        return await _dbContext.Interviews
                   .AsNoTracking()
                   .Where(i => i.Id == id && i.JobApplicationId == applicationId)
                   .ProjectToResponse()
                   .FirstOrDefaultAsync(ct)
               ?? throw new InterviewNotFoundException();
    }

    public async Task<InterviewResponse> CreateAsync(Guid applicationId, CreateInterviewCommand command, string userId,
        CancellationToken ct = default)
    {
        await EnsureApplicationOwnedAsync(applicationId, userId, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var interview = InterviewMapper.CreateCommandToEntity(command, applicationId);

        interview.Status = InterviewStatus.Scheduled;
        interview.CreatedAtUtc = now;
        interview.UpdatedAtUtc = now;

        _dbContext.Interviews.Add(interview);
        await _dbContext.SaveChangesAsync(ct);

        return InterviewMapper.ToResponse(interview);
    }

    public async Task<InterviewResponse> UpdateAsync(Guid applicationId, Guid id, UpdateInterviewCommand command,
        string userId, CancellationToken ct = default)
    {
        await EnsureApplicationOwnedAsync(applicationId, userId, ct);

        var interview = await GetInterviewOrThrowAsync(applicationId, id, ct);

        InterviewMapper.ApplyUpdate(command, interview);

        interview.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // Last write wins, as per the §8.5 in the spec
        await _dbContext.SaveChangesAsync(ct);

        return InterviewMapper.ToResponse(interview);
    }

    public async Task DeleteAsync(Guid applicationId, Guid id, string userId,
        CancellationToken ct = default)
    {
        await EnsureApplicationOwnedAsync(applicationId, userId, ct);

        var interview = await GetInterviewOrThrowAsync(applicationId, id, ct);

        _dbContext.Interviews.Remove(interview);
        await _dbContext.SaveChangesAsync(ct);
    }

    private async Task<Interview> GetInterviewOrThrowAsync(Guid applicationId, Guid id, CancellationToken ct)
    {
        return await _dbContext.Interviews
                   .FirstOrDefaultAsync(i => i.Id == id && i.JobApplicationId == applicationId, ct)
               ?? throw new InterviewNotFoundException();
    }

    private async Task EnsureApplicationOwnedAsync(Guid applicationId, string userId, CancellationToken ct = default)
    {
        var owned = await _dbContext.JobApplications
            .AnyAsync(a => a.Id == applicationId && a.UserId == userId, ct);

        if (!owned)
            throw new JobApplicationNotFoundException();
    }
}