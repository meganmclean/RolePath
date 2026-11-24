using System.Net;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;

namespace RolePath.Web.Components.Companies;

public partial class AddEditCompanyDialog
{
    private string? _errorMessage;

    private MudForm _form = default!;
    private bool _initialised;
    private bool _isSaving;
    private CompanyFormModel _model = new();

    private Dictionary<string, string[]> _serverErrors = [];

    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private IValidator<CreateCompanyCommand> CreateValidator { get; set; } = default!;

    [Inject]
    private IValidator<UpdateCompanyCommand> UpdateValidator { get; set; } = default!;

    [Inject]
    private ILogger<AddEditCompanyDialog> Logger { get; set; } = default!;

    [CascadingParameter]
    private IMudDialogInstance MudDialog { get; set; } = default!;

    [Parameter]
    public CompanyResponse? Company { get; set; }

    private bool IsEditMode => Company is not null;

    protected override void OnParametersSet()
    {
        if (_initialised)
            return;

        if (Company is not null)
            _model = new CompanyFormModel
            {
                Name = Company.Name,
                WebsiteUrl = Company.WebsiteUrl,
                Location = Company.Location,
                Notes = Company.Notes
            };

        _initialised = true;
    }

    private async Task<IEnumerable<string>> ValidateFieldAsync(
        object model,
        string propertyName)
    {
        if (_serverErrors.TryGetValue(propertyName, out var errors))
            return errors;

        if (IsEditMode)
        {
            var context = ValidationContext<UpdateCompanyCommand>
                .CreateWithOptions(
                    ToUpdateCommand(),
                    options => options.IncludeProperties(propertyName));

            var result = await UpdateValidator.ValidateAsync(context);

            return result.Errors.Select(e => e.ErrorMessage).ToArray();
        }

        var createContext = ValidationContext<CreateCompanyCommand>
            .CreateWithOptions(
                ToCreateCommand(),
                options => options.IncludeProperties(propertyName));

        var createResult = await CreateValidator.ValidateAsync(createContext);

        return createResult.Errors.Select(e => e.ErrorMessage).ToArray();
    }

    private async Task SaveAsync()
    {
        if (_isSaving)
            return;

        _errorMessage = null;
        _serverErrors.Clear();

        await _form.ValidateAsync();

        if (!_form.IsValid)
            return;

        _isSaving = true;

        try
        {
            CompanyResponse result;

            if (Company is not null)
                result = await CompanyApiClient.UpdateAsync(
                    Company.Id,
                    ToUpdateCommand());
            else
                result = await CompanyApiClient.CreateAsync(
                    ToCreateCommand());

            MudDialog.Close(DialogResult.Ok(result));
        }
        catch (ApiException ex)
        {
            await HandleApiErrorAsync(ex);
        }
        catch (UnauthorizedAccessException)
        {
            _errorMessage = "Please sign in again to continue.";
        }
        catch (HttpRequestException ex)
        {
            Logger.LogWarning(ex, "Unable to connect to the Company API");

            _errorMessage =
                "Unable to communicate with the server. Please try again.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to save company");

            _errorMessage =
                "Something went wrong while saving the company.";
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task HandleApiErrorAsync(ApiException ex)
    {
        switch (ex.StatusCode)
        {
            case HttpStatusCode.BadRequest when ex.Errors is { Count: > 0 }:
                _serverErrors = new Dictionary<string, string[]>(ex.Errors);
                _errorMessage = ex.Message;

                await _form.ValidateAsync();
                break;

            case HttpStatusCode.Conflict:
                _errorMessage = ex.Code == "company_name_duplicate"
                    ? "A company with this name already exists."
                    : ex.Message;
                break;

            case HttpStatusCode.Unauthorized:
                _errorMessage = "Your session is no longer valid. Please sign in again.";
                ;
                break;

            case HttpStatusCode.NotFound:
                _errorMessage = "This company no longer exists.";
                break;

            default:
                Logger.LogWarning("Company API returned {StatusCode}", (int)ex.StatusCode);

                _errorMessage = "Unable to save the company. Please try again.";
                break;
        }
    }

    private void ClearServerError(string propertyName)
    {
        _serverErrors.Remove(propertyName);
    }

    private CreateCompanyCommand ToCreateCommand()
    {
        return new CreateCompanyCommand(
            _model.Name,
            NormaliseOptionalUrl(_model.WebsiteUrl),
            _model.Location,
            _model.Notes);
    }

    private UpdateCompanyCommand ToUpdateCommand()
    {
        return new UpdateCompanyCommand(
            _model.Name,
            NormaliseOptionalUrl(_model.WebsiteUrl),
            _model.Location,
            _model.Notes);
    }

    private void Cancel()
    {
        MudDialog.Cancel();
    }

    private static string? NormaliseOptionalUrl(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed class CompanyFormModel
    {
        public string? Name { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? Location { get; set; }
        public string? Notes { get; set; }
    }
}