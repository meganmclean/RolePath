using Microsoft.EntityFrameworkCore;
using RolePath.Application.Common.Time;
using RolePath.Application.FollowUps;
using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Exceptions;
using RolePath.Application.FollowUps.Responses;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Domain.Rules;
using RolePath.Infrastructure.Mappings;
using RolePath.Infrastructure.Persistence;
using RolePath.Infrastructure.Persistence.Queries;

namespace RolePath.Infrastructure.Services;

public class FollowUpService : IFollowUpService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IUserClock _clock;

    public FollowUpService(ApplicationDbContext dbContext, TimeProvider timeProvider, IUserClock clock)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _clock = clock;
    }

    public async Task<IReadOnlyList<FollowUpResponse>> GetForApplicationAsync(Guid applicationId, string userId,
        CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        return await _dbContext.FollowUps
            .AsNoTracking()
            .Where(f => f.JobApplicationId == applicationId)
            .OrderBy(f => f.DueOn)
            .ThenBy(f => f.CreatedAtUtc)
            .ProjectToResponse()
            .ToListAsync(ct);
    }

    public async Task<FollowUpResponse> GetByIdAsync(Guid applicationId, Guid id, string userId,
        CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        return await _dbContext.FollowUps
                   .AsNoTracking()
                   .Where(f => f.Id == id && f.JobApplicationId == applicationId)
                   .ProjectToResponse()
                   .FirstOrDefaultAsync(ct)
               ?? throw new FollowUpNotFoundException();
    }

    public async Task<FollowUpResponse> CreateAsync(Guid applicationId, CreateFollowUpCommand command, string userId,
        CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        var followUp = FollowUpMapper.CreateCommandToEntity(command, applicationId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        followUp.CreatedAtUtc = now;
        followUp.UpdatedAtUtc = now;

        _dbContext.FollowUps.Add(followUp);
        await _dbContext.SaveChangesAsync(ct);

        return FollowUpMapper.ToResponse(followUp);
    }

    public async Task<FollowUpResponse> UpdateAsync(Guid applicationId, Guid id, UpdateFollowUpCommand command,
        string userId, CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        var followUp = await GetFollowUpOrThrowAsync(applicationId, id, ct);

        FollowUpMapper.ApplyUpdate(command, followUp);

        followUp.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // Last write wins: follow-ups have no concurrency token, and changing one
        // doesn't touch the application's Version or UpdatedAtUtc (spec §8.5).
        await _dbContext.SaveChangesAsync(ct);

        return FollowUpMapper.ToResponse(followUp);
    }

    public async Task DeleteAsync(Guid applicationId, Guid id, string userId, CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        var followUp = await GetFollowUpOrThrowAsync(applicationId, id, ct);

        _dbContext.FollowUps.Remove(followUp);

        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<FollowUpResponse> CompleteAsync(Guid applicationId, Guid id, string userId,
        CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        var followUp = await GetFollowUpOrThrowAsync(applicationId, id, ct);

        if (followUp.CompletedAtUtc is not null)
            return FollowUpMapper.ToResponse(followUp);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        followUp.CompletedAtUtc = now;
        followUp.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync(ct);

        return FollowUpMapper.ToResponse(followUp);
    }

    public async Task<FollowUpResponse> ReopenAsync(Guid applicationId, Guid id, string userId,
        CancellationToken ct = default)
    {
        await _dbContext.JobApplications.EnsureOwnedAsync(applicationId, userId, ct);

        var followUp = await GetFollowUpOrThrowAsync(applicationId, id, ct);

        if (followUp.CompletedAtUtc is null)
            return FollowUpMapper.ToResponse(followUp);

        followUp.CompletedAtUtc = null;
        followUp.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _dbContext.SaveChangesAsync(ct);

        return FollowUpMapper.ToResponse(followUp);
    }

    public async Task<OutstandingFollowUpsResponse> GetOutstandingAsync(string userId, CancellationToken ct = default)
    {
        var today = _clock.Today;
        var lastUpcomingDay = today.AddDays(FollowUpDueRules.UpcomingDays);

        var items = await _dbContext.FollowUps
            .AsNoTracking()
            .Where(f => f.JobApplication.UserId == userId
                        && !f.JobApplication.IsArchived
                        && f.CompletedAtUtc == null
                        && f.DueOn <= lastUpcomingDay)
            .OrderBy(f => f.DueOn)
            .ThenBy(f => f.CreatedAtUtc)
            .ProjectToOutstanding()
            .ToListAsync(ct);

        var groups = items.ToLookup(i => FollowUpDueRules.Classify(i.DueOn, today));

        return new OutstandingFollowUpsResponse(
            Overdue: [.. groups[FollowUpDueGroup.Overdue]],
            DueToday: [.. groups[FollowUpDueGroup.DueToday]],
            Upcoming: [.. groups[FollowUpDueGroup.Upcoming]]
        );
    }

    private async Task<FollowUp> GetFollowUpOrThrowAsync(Guid applicationId, Guid id, CancellationToken ct)
    {
        return await _dbContext.FollowUps
                   .FirstOrDefaultAsync(f => f.Id == id && f.JobApplicationId == applicationId, ct) ??
               throw new FollowUpNotFoundException();
    }
}