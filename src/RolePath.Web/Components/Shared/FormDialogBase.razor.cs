using FluentValidation;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Web.ApiClients;

namespace RolePath.Web.Components.Shared;

/// <summary>
/// Shared plumbing for add/edit dialogs that post a form to the API: saving state, FluentValidation per
/// field, server-side validation errors, and exception-to-message mapping.
/// Derived dialogs supply the model, the validators, and the actual API call.
/// </summary>
public abstract class FormDialogBase : ComponentBase
{
    private readonly HashSet<string> _renderedProperties = new (StringComparer.OrdinalIgnoreCase);
    
    private Dictionary<string, string[]> _serverErrors = new(StringComparer.OrdinalIgnoreCase);
    
    [Inject]
    protected IDialogService DialogService { get; set; } = default!;
    
    [Inject]
    protected IApiCallRunner ApiRunner { get; set; } = default!;
    
    [CascadingParameter]
    protected IMudDialogInstance MudDialog { get; set; } = default!;

    protected MudForm? Form = default!;
    
    protected bool IsSaving { get; private set; }
    
    protected string? ErrorMessage { get; private set; }

    protected async Task<ApiCallResult> RunApiAsync(Func<Task> call,
        string failureMessage = "An unexpected error occurred. Please try again.")
    {
        var result = await ApiRunner.RunAsync(call, failureMessage, MapApiError);
        await ApplyFailureAsync(result);
        return result;
    }
    
    protected async Task<ApiCallResult<T>> RunApiAsync<T>(Func<Task<T>> call,
        string failureMessage = "An unexpected error occurred. Please try again.")
    {
        var result = await ApiRunner.RunAsync(call, failureMessage, MapApiError);
        await ApplyFailureAsync(result);
        return result;
    }

    private async Task ApplyFailureAsync(ApiCallResult callResult)
    {
        if (!callResult.Succeeded)
            ErrorMessage = callResult.ErrorMessage;

        if (callResult.FieldErrors is { Count: > 0 } fieldErrors)
        {
            _serverErrors = new Dictionary<string, string[]>(fieldErrors, StringComparer.OrdinalIgnoreCase);
            
            if (Form is not null)
                await Form.ValidateAsync();

            var unmatched = fieldErrors
                .Where(e => !_renderedProperties.Contains(e.Key))
                .SelectMany(e => e.Value)
                .ToList();

            if (unmatched.Count > 0)
                ErrorMessage = string.Join(" ", [ErrorMessage, .. unmatched]);
        }
    }
    
    /// <summary>
    /// Validates the form, runs <paramref name="save"/>, and closes the dialog with the result.
    /// All failure handling lives here, so derived dialogs only describe the API call.
    /// </summary>
    protected async Task SubmitAsync<TResult>(Func<Task<TResult>> save)
    {
        if (IsSaving)
            return;

        ErrorMessage = null;
        _serverErrors.Clear();

        if(Form is not null)
        {
            await Form.ValidateAsync();

            if (!Form.IsValid)
            {
                ErrorMessage = ApiErrorMessages.ValidationFailed;
                return;
            }
        }

        IsSaving = true;

        try
        {
            var result = await RunApiAsync(save);

            if (result.Succeeded)
                MudDialog.Close(DialogResult.Ok(result.Value));
        }
        finally
        {
            IsSaving = false;
        }
    }
    
    /// <summary>
    /// Validates one property with FluentValidation. Server errors from the last save take priority
    /// until the user edits the field (see <see cref="ClearServerError"/>).
    /// </summary>
    protected async Task<IEnumerable<string>> ValidatePropertyAsync<T>(
        IValidator<T> validator, T instance, string propertyName)
    {
        _renderedProperties.Add(propertyName);
        
        if (_serverErrors.TryGetValue(propertyName, out var serverErrors))
            return serverErrors;

        var context = ValidationContext<T>.CreateWithOptions(
            instance, options => options.IncludeProperties(propertyName));

        var result = await validator.ValidateAsync(context);

        return result.Errors.Select(e => e.ErrorMessage).ToArray();
    }
    
    protected void ClearServerError(string propertyName) => _serverErrors.Remove(propertyName);

    /// <summary>
    /// Entity-specific messages (duplicate names, concurrency conflicts, "no longer exists").
    /// Return null to fall back to the generic handling.
    /// </summary>
    protected virtual string? MapApiError(ApiException ex) => null;
}