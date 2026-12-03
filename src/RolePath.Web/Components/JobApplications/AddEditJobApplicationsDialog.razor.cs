using System.Net;
using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Companies.Responses;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.Companies;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.JobApplications;

public partial class AddEditJobApplicationsDialog : FormDialogBase
{
    private static readonly string[] Currencies = ["AUD", "USD", "EUR", "GBP", "NZD", "CAD"];
    
    private ApplicationFormModel? _model;
    private ApplicationFormModel _originalModel = new();
    
    private IReadOnlyList<CompanyResponse> _companies = [];
    private bool _loadingCompanies = true;

    [Inject]
    private IJobApplicationApiClient ApplicationApiClient { get; set; } = default!;
    
    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private IValidator<CreateJobApplicationCommand> CreateValidator { get; set; } = default!;

    [Inject]
    private IValidator<UpdateJobApplicationCommand> UpdateValidator { get; set; } = default!;
    
    [Parameter]
    public JobApplicationResponse? Application { get; set; }

    private bool IsEditMode => Application is not null;

    private bool HasUnsavedChanges => _model != _originalModel;
    
    protected override async Task OnInitializedAsync()
    {
        _model = Application is not null 
            ? From(Application) 
            : new ApplicationFormModel();

        _originalModel = _model with { };
        
        await LoadCompaniesAsync();
    }

    private async Task LoadCompaniesAsync()
    {
        _loadingCompanies = true;
        
        var result = await RunApiAsync(async () => _companies = await CompanyApiClient.GetAllAsync(null),
            "An unexpected error occurred while fetching the companies. Please try again.");

        if (result.Succeeded)
            _companies = result.Value!;
        
        _loadingCompanies = false;
    }

    private Task<IEnumerable<string>> ValidateFieldAsync(object model, string propertyName)
    {
        return IsEditMode
            ? ValidatePropertyAsync(UpdateValidator, ToUpdateCommand(), propertyName)
            : ValidatePropertyAsync(CreateValidator, ToCreateCommand(), propertyName);
    }
    
    private async Task SaveAsync()
    {
        await SubmitAsync(() => Application is { } application
            ? ApplicationApiClient.UpdateAsync(application.Id, ToUpdateCommand())
            : ApplicationApiClient.CreateAsync(ToCreateCommand()));
    }
    
    private Task<IEnumerable<Guid?>> SearchCompaniesAsync(string? text, CancellationToken ct)
    {
        var showAll = string.IsNullOrWhiteSpace(text) || text == CompanyDisplayName(_model!.CompanyId);
        
        IEnumerable<CompanyResponse> matches = showAll 
            ? _companies
            : _companies.Where(c => c.Name.Contains(text!, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(matches.Select(c => (Guid?)c.Id));
    }

    private string? CompanyDisplayName(Guid? id)
    {
        if (id is null)
            return null;
        
        return _companies.FirstOrDefault(c => c.Id == id)?.Name 
               ?? (id == _model!.CompanyId ? _model.CompanyName : null);
    }

    private async Task AddCompanyAsync()
    {
        var dialog = await DialogService.ShowAsync<AddEditCompanyDialog>();
        
        var result = await dialog.Result;

        if (result is { Canceled: false })
            await LoadCompaniesAsync();
    }

    protected override string? MapApiError(ApiException ex) => ex switch
    {
        { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.CompanyNotFound }
            => "This company no longer exists.",
        { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.JobApplicationNotFound }
            => "This job application no longer exists.",
        { StatusCode: HttpStatusCode.Conflict, Code: ApiErrorCodes.ConcurrencyConflict } 
            => ApiMessages.ConcurrencyConflict,
        { StatusCode: HttpStatusCode.BadRequest, Code: ApiErrorCodes.InvalidJobApplication } => ex.Message,
        { StatusCode: HttpStatusCode.Conflict } => ex.Message,
        {StatusCode: HttpStatusCode.InternalServerError } => ex.Message,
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

    public static ApplicationFormModel From(JobApplicationResponse response) => new()
    {
        Id = response.Id,
        CompanyId = response.CompanyId,
        CompanyName = response.CompanyName,
        JobTitle = response.JobTitle,
        JobUrl = response.JobUrl,
        Location = response.Location,
        WorkArrangement = response.WorkArrangement,
        EmploymentType = response.EmploymentType,
        Status = response.Status,
        AppliedOn = response.AppliedOn?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
        SalaryMin = response.SalaryMin,
        SalaryMax = response.SalaryMax,
        SalaryCurrency = response.SalaryCurrency ?? null,
        SalaryPeriod = response.SalaryPeriod,
        Notes = response.Notes,
        IsArchived = response.IsArchived,
        Version = response.Version
    };
    
    public sealed record ApplicationFormModel
    {
        public Guid? Id { get; set; }
        public Guid? CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public string? JobUrl { get; set; }
        public string? Location { get; set; }
        public WorkArrangement WorkArrangement { get; set; }
        public EmploymentType EmploymentType { get; set; }
        public ApplicationStatus Status { get; set; }
        public DateTime? AppliedOn { get; set; }
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public string? SalaryCurrency { get; set; }
        public SalaryPeriod? SalaryPeriod { get; set; }             
        public string? Notes { get; set; }
        public bool IsArchived { get; set; }
        public Guid Version { get; set; }
    }

    private CreateJobApplicationCommand ToCreateCommand() =>
        new(
            _model!.CompanyId ?? Guid.Empty,
            _model.JobTitle,
            _model.JobUrl,
            _model.Location,
            _model.WorkArrangement,
            _model.EmploymentType,
            _model.AppliedOn is { } appliedOn ? DateOnly.FromDateTime(appliedOn) : null,
            _model.SalaryMin,
            _model.SalaryMax,
            _model.SalaryCurrency,
            _model.SalaryPeriod,
            _model.Notes
        );

    private UpdateJobApplicationCommand ToUpdateCommand() =>
        new(
            _model!.CompanyId ?? Guid.Empty,
            _model.JobTitle,
            _model.JobUrl,
            _model.Location,
            _model.WorkArrangement,
            _model.EmploymentType,
            _model.AppliedOn is { } appliedOn ? DateOnly.FromDateTime(appliedOn) : null,
            _model.SalaryMin,
            _model.SalaryMax,
            _model.SalaryCurrency,
            _model.SalaryPeriod,
            _model.Notes,
            _model.Version
        );
}