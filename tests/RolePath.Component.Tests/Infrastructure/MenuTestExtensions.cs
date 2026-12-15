using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace RolePath.Component.Tests.Infrastructure;

public static class MenuTestExtensions
{
    /// <summary>
    /// Opens the menu whose button has the given aria-label and clicks the item whose text contains
    /// <paramref name="item"/>. MudBlazor renders menu items in the popover provider, not the component.
    /// </summary>
    public static async Task ChooseMenuItemAsync<TComponent>(this IRenderedComponent<TComponent> component,
        IRenderedComponent<MudPopoverProvider> popoverProvider, string menuLabel, string item)
        where TComponent : IComponent
    {
        var menuItem = await component.OpenMenuItemAsync(popoverProvider, menuLabel, item);
        await menuItem.ClickAsync();
    }

    public static async Task<IElement> OpenMenuItemAsync<TComponent>(this IRenderedComponent<TComponent> component,
        IRenderedComponent<MudPopoverProvider> popoverProvider, string menuLabel, string item)
        where TComponent : IComponent
    {
        await component.WaitForElement($"button[aria-label='{menuLabel}']").ClickAsync();
        
        return popoverProvider.WaitForElements(".mud-menu-item").Single(e => e.TextContent.Contains(item));
    }
}