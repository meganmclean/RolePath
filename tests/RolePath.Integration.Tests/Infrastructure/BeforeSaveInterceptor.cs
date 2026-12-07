using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace RolePath.Integration.Tests.Infrastructure;

/// <summary>
/// Runs a callback once, just before the context writes to the database.
/// Lets a test commit a competing change in the gap between a service's
/// pre-check and its SaveChanges, i.e. a deterministic race.
/// </summary>
internal sealed class BeforeSaveInterceptor(Func<CancellationToken, Task> beforeSave)
    : SaveChangesInterceptor
{
    public bool HasRun { get; private set; }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (!HasRun)
        {
            HasRun = true;
            await beforeSave(cancellationToken);
        }

        return result;
    }
}