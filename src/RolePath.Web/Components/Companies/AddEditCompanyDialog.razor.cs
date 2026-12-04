using System.Net;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using RolePath.Application.Common;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Companies;

public partial class AddEditCompanyDialog : FormDialogBase
{
    private CompanyFormModel _model = new();
    private CompanyFormModel _originalModel = new();
    
    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private IValidator<CreateCompanyCommand> CreateValidator { get; set; } = default!;

    [Inject]
    private IValidator<UpdateCompanyCommand> UpdateValidator { get; set; } = default!;

    [Parameter]
    public CompanyResponse? Company { get; set; }

    private bool IsEditMode => Company is not null;

    private bool HasUnsavedChanges => _model != _originalModel;
    
    protected override void OnInitialized()
    {
        if (Company is not null)
            _model = new CompanyFormModel
            {
                Name = Company.Name,
                WebsiteUrl = Company.WebsiteUrl,
                Location = Company.Location,
                Notes = Company.Notes
            };

        _originalModel = _model with { };
    }

    private Task<IEnumerable<string>> ValidateFieldAsync(object model, string propertyName)
    {
        return IsEditMode
            ? ValidatePropertyAsync(UpdateValidator, ToUpdateCommand(), propertyName)
            : ValidatePropertyAsync(CreateValidator, ToCreateCommand(), propertyName);
    }

    private Task SaveAsync()
    {
        return SubmitAsync(() => Company is { } company
            ? CompanyApiClient.UpdateAsync(company.Id, ToUpdateCommand())
            : CompanyApiClient.CreateAsync(ToCreateCommand()));
    }

    protected override string? MapApiError(ApiException ex) => ex switch
    {
        { StatusCode: HttpStatusCode.Conflict, Code: ApiErrorCodes.DuplicateCompanyName }
            => "A company with this name already exists.",
        { StatusCode: HttpStatusCode.Conflict, Code: ApiErrorCodes.ConcurrencyConflict } => ApiMessages.ConcurrencyConflict,
        { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.CompanyNotFound } => "This company no longer exists.",
        { StatusCode: HttpStatusCode.Conflict } => ex.Message,
        { StatusCode: HttpStatusCode.NotFound } => "This company no longer exists.",
        _ => null
    };

    private async Task CancelAsync()
    {
        if (!HasUnsavedChanges)
        {
            MudDialog.Cancel();
            return;
        }
        
        var discard = await DialogService.ShowMessageBoxAsync(
            title: "Discard unsaved changes?",
            message: "You have unsaved changes. If you close the dialog, your changes will be lost.",
            yesText: "Discard changes",
            cancelText: "Keep editing");

        if (discard == true)
            MudDialog.Cancel();
    }
    
    private CreateCompanyCommand ToCreateCommand()
    {
        return new CreateCompanyCommand(
            _model.Name!,
            NormaliseOptionalUrl(_model.WebsiteUrl),
            _model.Location,
            _model.Notes);
    }

    private UpdateCompanyCommand ToUpdateCommand()
    {
        return new UpdateCompanyCommand(
            _model.Name!,
            NormaliseOptionalUrl(_model.WebsiteUrl),
            _model.Location,
            _model.Notes);
    }

    private static string? NormaliseOptionalUrl(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private record CompanyFormModel
    {
        public string? Name { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? Location { get; set; }
        public string? Notes { get; set; }
    }
}