using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Web.Components.Shared;

namespace RolePath.Component.Tests.Components.Shared;

public class ErrorFallbackTests
{
    [Fact]
    public async Task WhenChildThrows_ShowsFallbackWithoutExceptionDetails()
    {
        await using var context = new ComponentTestContext();
        
        // supply the boundary's two content slots 
        var boundary = context.Render<ErrorBoundary>(parameters => parameters
            .AddChildContent<ThrowingComponent>(child => child
                .Add(c => c.Switch, new ThrowSwitch()))
            .Add<ErrorFallback, Exception>(
                p => p.ErrorContent, 
                _ => fallback => fallback
                    .Add(f => f.OnTryAgain, () => { })));

        boundary.Markup.Should().Contain("Something went wrong");
        boundary.FindComponents<ErrorFallback>().Should().ContainSingle();

        boundary.Markup.Should().NotContain("Boom");
        boundary.Markup.Should().NotContain(nameof(InvalidOperationException));
        boundary.Markup.Should().NotContain("Content rendered");
    }

    [Fact]
    public async Task WhenTryAgainClicked_RecoversAndRendersContent()
    {
        await using var context = new ComponentTestContext();
        
        var throwSwitch = new ThrowSwitch();
        IRenderedComponent<ErrorBoundary> boundary = null!;

        boundary = context.Render<ErrorBoundary>(parameters => parameters
            .AddChildContent<ThrowingComponent>(child => child
                .Add(c => c.Switch, throwSwitch))
            .Add<ErrorFallback, Exception>(
                p => p.ErrorContent,
                _ => fallback => fallback
                    .Add(f => f.OnTryAgain, () => boundary.Instance.Recover())));
        
        boundary.Markup.Should().Contain("Something went wrong");

        throwSwitch.ShouldThrow = false;

        var tryAgain = boundary.FindAll("button").Single(b => b.TextContent.Trim() == "Try again");
        await tryAgain.ClickAsync();
        
        boundary.WaitForAssertion(() =>
        {
            boundary.Markup.Should().Contain("Content rendered");
            boundary.FindComponents<ErrorFallback>().Should().BeEmpty();
        });
    }
}