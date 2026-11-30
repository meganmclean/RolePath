using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Web.ApiClients;

namespace RolePath.Web.Components.Shared;

public abstract class DataGridPageBase : ComponentBase
{
    protected string? ErrorMessage { get; set; }
    protected bool IsLoading { get; set; }
    
    [Inject]
    protected IApiCallRunner ApiRunner { get; set; } = default!;
    
    [Inject]
    protected IDialogService DialogService { get; set; } = default!;
    
    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;
    
    [Inject]
    protected ISnackbar Snackbar { get; set; } = default!;
    
    protected virtual string? MapApiError(ApiException ex) => null;

    protected async Task<ApiCallResult<T>> LoadAsync<T>(Func<Task<T>> load, string failureMessage, CancellationToken ct = default)
    {
        ErrorMessage = null;
        IsLoading = true;

        var result = await ApiRunner.RunAsync(load, failureMessage, MapApiError, ct);

        // A new request has taken over so leave IsLoading and the alert to it
        if (result.Cancelled)
            return result;
        
        ErrorMessage = result.ErrorMessage;
        IsLoading = false;
        StateHasChanged();
        
        return result;
    }

    protected async Task<bool> PerformAsync(Func<Task> action, string failureMessage)
    {
        var result = await ApiRunner.RunAsync(action, failureMessage, MapApiError);

        if (!result.Succeeded)
            Snackbar.Add(result.ErrorMessage!, Severity.Error);

        return result.Succeeded;
    }
}