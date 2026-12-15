using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace RolePath.Web.Components.Shared;

public static class DialogServiceExtensions
{
    public static async Task<bool> ShowAndWaitAsync<TDialog>(this IDialogService dialogService, string title,
        DialogParameters<TDialog>? parameters = null) where TDialog : IComponent
    {
        var reference = parameters is null
            ? await dialogService.ShowAsync<TDialog>(title)
            : await dialogService.ShowAsync<TDialog>(title, parameters);

        var result = await reference.Result;

        return result is { Canceled: false };
    }

    public static async Task<TResult?> ShowForResultAsync<TDialog, TResult>(this IDialogService dialogService,
        string title, DialogParameters<TDialog> parameters) where TDialog : IComponent where TResult : class
    {
        var reference = await dialogService.ShowAsync<TDialog>(title, parameters);
        
        var result = await reference.Result;

        return result is { Canceled: false, Data: TResult value } ? value : null;
    }
}