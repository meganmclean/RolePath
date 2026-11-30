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
}