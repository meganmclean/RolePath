namespace RolePath.Component.Tests.Infrastructure;

/// <summary>
/// Lets a test decide, between renders, whether ThrowingComponent throws.
/// </summary>
public sealed class ThrowSwitch
{
    public bool ShouldThrow { get; set; } = true;
}