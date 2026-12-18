using System;
using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace RolePath.Component.Tests.Infrastructure;

internal static class MenuTestExtensions
{
    /// <summary>
    /// Opens the menu whose button has the given aria-label and clicks the item whose text contains
    /// <paramref name="item" />. MudBlazor renders menu items in the popover provider, not the component.
    /// </summary>
    public static async Task ChooseMenuItemAsync<TComponent>(this IRenderedComponent<TComponent> component,
        IRenderedComponent<MudPopoverProvider> popoverProvider, string menuLabel, string item)
        where TComponent : IComponent
    {
        var menuItem = await component.OpenMenuItemAsync(popoverProvider, menuLabel, item);
        await menuItem.ClickAsync();
    }

    /// <summary>
    /// Opens the menu and returns the item without clicking it. Use when the item's handler awaits a dialog:
    /// click without awaiting, answer the dialog, then await the click.
    /// </summary>
    public static async Task<IElement> OpenMenuItemAsync<TComponent>(this IRenderedComponent<TComponent> component,
        IRenderedComponent<MudPopoverProvider> popoverProvider, string menuLabel, string item)
        where TComponent : IComponent
    {
        await component.WaitForElement($"button[aria-label='{menuLabel}']").ClickAsync();

        var items = popoverProvider.WaitForElements(".mud-menu-item");

        var matches = items
            .Where(e => e.TextContent.Contains(item))
            .ToList();

        if (matches.Count == 1)
            return matches[0];

        var found = string.Join(", ", items.Select(e => $"'{e.TextContent.Trim()}'"));

        throw new InvalidOperationException(
            $"Expected one menu item '{item}' in menu '{menuLabel}' but found {matches.Count}. Items present: {found}");
    }
}