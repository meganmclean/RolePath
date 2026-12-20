using Microsoft.EntityFrameworkCore;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Persistence.Queries;

internal static class JobApplicationQueryExtensions
{
    public static async Task EnsureOwnedAsync(this IQueryable<JobApplication> applications, Guid applicationId,
        string userId, CancellationToken ct)
    {
        var owned = await applications.AnyAsync(a => a.Id == applicationId && a.UserId == userId, ct);

        if (!owned)
            throw new JobApplicationNotFoundException();
    }
}