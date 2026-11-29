using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Pages.Companies;

public partial class Companies
{
    private IReadOnlyList<CompanyResponse> _companies = [];
    private string? _errorMessage = string.Empty;
    private bool _isLoading;

    [Inject]
    private IApiCallRunner ApiRunner { get; set; } = default!;
    
    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;
    
    [Inject]
    private ICompanyApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ILogger<Companies> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        await LoadCompaniesAsync();
    }

    private async Task LoadCompaniesAsync()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            var result = await ApiRunner.RunAsync(
                async () => await ApiClient.GetAllAsync(),
                "An unexpected error occurred while fetching the companies. Please try again.",
                MapApiErrors);
            
            if(!result.Succeeded)
            {
                _errorMessage = result.ErrorMessage;
                return;
            }

            _companies = result.Value ?? [];
        }
        finally
        {
            _isLoading = false;
        }
    }
    
    private string? MapApiErrors(ApiException ex)
    {
        return ex switch
        {
            { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.CompanyNotFound }
                => "This company no longer exists.",
            { StatusCode: HttpStatusCode.Forbidden } => ApiMessages.Forbidden,
            { StatusCode: HttpStatusCode.Unauthorized } => ApiMessages.SessionExpired,
            _ => null
        };
    }

    private void OnRowClick(DataGridRowClickEventArgs<CompanyResponse> args)
    {
        NavigationManager.NavigateTo($"/companies/{args.Item.Id}");
    }
    
    private async Task OpenAddDialogAsync()
    {
        if(await DialogService.ShowAndWaitAsync<AddEditCompanyDialog>("Add Company"))
            await LoadCompaniesAsync();
    }

    private async Task OpenEditDialogAsync(CompanyResponse company)
    {
        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company }
        };
        
        if(await DialogService.ShowAndWaitAsync<AddEditCompanyDialog>("Edit Company", parameters))
            await LoadCompaniesAsync();
        
    }

    private async Task OpenDeleteDialogAsync(CompanyResponse company)
    {
        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, company.Id },
            { x => x.CompanyName, company.Name }
        };

        if(await DialogService.ShowAndWaitAsync<DeleteCompanyDialog>("Delete Company", parameters))
            await LoadCompaniesAsync();
    }
}