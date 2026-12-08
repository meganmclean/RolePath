using System;
using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace RolePath.Component.Tests.Infrastructure;

internal static class DialogTestExtensions
{
    public static async Task<IDialogReference> OpenDialogAsync<TDialog>(this IRenderedComponent<MudDialogProvider> provider,
        string title, DialogParameters<TDialog>? parameters = null)
        where TDialog : IComponent
    {
        var dialogService = provider.Services.GetRequiredService<IDialogService>();
        
        var dialogReference = await provider.InvokeAsync(() =>
            dialogService.ShowAsync<TDialog>(title, parameters ?? new DialogParameters<TDialog>()));
        
        return dialogReference;
    }

    public static IElement DialogButton(this IRenderedComponent<MudDialogProvider> provider, string text)
    {
        var buttons = provider.FindAll(".mud-dialog-actions button");
        
        var matches = buttons
                .Where(b => b.TextContent.Trim() == text)
                .ToList();
        
        if(matches.Count == 1)
            return matches[0];

        var found = string.Join(", ", buttons.Select(b => $"'{b.TextContent.Trim()}'"));
        
        throw new InvalidOperationException($"Expected one dialog button '{text}' but found {matches.Count}. Buttons present: {found}");
    }

    public static IRenderedComponent<TComponent> Field<TComponent, TValue>(
        this IRenderedComponent<MudDialogProvider> provider, string label) where TComponent : MudBaseInput<TValue>
    {
        var fields = provider.FindComponents<TComponent>();
        
        var matches = fields
            .Where(f => f.Instance.Label == label)
            .ToList();

        if (matches.Count == 1)
            return matches[0];
        
        var found = string.Join(", ", fields.Select(f => $"'{f.Instance.Label}'"));
        
        throw new InvalidOperationException($"Expected one {typeof(TComponent).Name} with label '{label}' but found {matches.Count}. Fields present: {found}");
    }

    public static Task SetFieldAsync<TComponent, TValue>(this IRenderedComponent<MudDialogProvider> provider,
        string label, TValue? value) where TComponent : MudBaseInput<TValue>
    {
        var field = provider.Field<TComponent, TValue>(label);
        
        return provider.InvokeAsync(() => field.Instance.ValueChanged.InvokeAsync(value));
    }
    
    public static IRenderedComponent<MudTextField<string>> TextField(this IRenderedComponent<MudDialogProvider> provider, string label)
    {
        return provider.Field<MudTextField<string>, string>(label);
    }
    
    public static Task SetTextFieldAsync(
        this IRenderedComponent<MudDialogProvider> provider, string label, string? value)
        => provider.SetFieldAsync<MudTextField<string>, string>(label, value);
}