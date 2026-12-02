using FluentAssertions;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Integration.Tests.Infrastructure.Persistence;

/// <summary>
/// A service whose next SaveChanges is preceded by a competing change from
/// "another request", simulating a race in the gap between the service's
/// checks and its write. Dispose to release the service's DbContext.
/// </summary>
public sealed class RaceScenario<TService> : IAsyncDisposable
{
    private readonly ApplicationDbContext _serviceContext;
    private readonly BeforeSaveInterceptor _interceptor;

    internal RaceScenario(ApplicationDbContext serviceContext, BeforeSaveInterceptor interceptor, TService service)
    {
        _serviceContext = serviceContext;
        _interceptor = interceptor;
        Service = service;
    }
    
    public TService Service { get; }

    /// <summary>
    /// Runs the action against the service and returns the exception it threw
    /// (or null). Fails first if the competing change never ran, so a broken
    /// race setup can't masquerade as a passing or misleading result.
    /// </summary>
    public async Task<Exception?> ActAsync(Func<TService, Task> action)
    {
        var exception = await Record.ExceptionAsync(() => action(Service));
        
        _interceptor.HasRun.Should().BeTrue("the competing change must run inside the race window");
        
        return exception;
    }
    
    
    public async ValueTask DisposeAsync() => _serviceContext.DisposeAsync();
}