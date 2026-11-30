using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;
using RolePath.Web.Components.Shared;
using RolePath.Web.Routing;

namespace RolePath.Web.Components.Pages.Companies;

public partial class Companies : DataGridPageBase
{
    private IReadOnlyList<CompanyResponse> _companies = [];

    [Inject]
    private ICompanyApiClient ApiClient { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        await LoadCompaniesAsync();
    }

    private async Task LoadCompaniesAsync()
    {
        ErrorMessage = string.Empty;
        _companies = [];
        IsLoading = true;
        
        try
        {
            var result = await LoadAsync(
                () => ApiClient.GetAllAsync(),
                "An unexpected error occurred while loading companies. Please try again.");
        
            if(!result.Succeeded)
            {
                ErrorMessage = result.ErrorMessage;
                _companies = [];
                return;
            }

            _companies = result.Value!;
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    protected override string? MapApiError(ApiException ex)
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
        NavigationManager.NavigateTo(AppRoutes.Company(args.Item.Id));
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