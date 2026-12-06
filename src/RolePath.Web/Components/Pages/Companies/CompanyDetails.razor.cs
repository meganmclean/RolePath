using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;
using RolePath.Web.Components.Shared;
using RolePath.Web.Enums;
using RolePath.Web.Routing;

namespace RolePath.Web.Components.Pages.Companies;

public partial class CompanyDetails : ComponentBase
{
    private const string DefaultError = "An unexpected error occurred while retrieving the Company. Please try again.";

    private PageState _state = PageState.Loading;
    private CompanyResponse? Company { get; set; }
    private string? ErrorMessage { get; set; } = string.Empty;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ICompanyApiClient ApiClient { get; set; } = default!;

    [Inject]
    private IApiCallRunner ApiCallRunner { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        await GetCompaniesAsync();
    }

    private async Task GetCompaniesAsync()
    {
        ErrorMessage = string.Empty;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.GetByIdAsync(Id),
            DefaultError);

        if (result.ErrorCode == ApiErrorCodes.CompanyNotFound)
        {
            NavigationManager.NotFound();
            return;
        }

        if (!result.Succeeded)
        {
            ErrorMessage = result.ErrorMessage;
            _state = PageState.Error;
            return;
        }

        Company = result.Value;
        _state = PageState.Loaded;
    }

    private async Task ReloadFromErrorState()
    {
        _state = PageState.Loading;
        await GetCompaniesAsync();
    }
    
    private async Task OpenEditDialogAsync()
    {
        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, Company }
        };

        if (await DialogService.ShowAndWaitAsync("Edit Company", parameters))
            await GetCompaniesAsync();
    }

    private async Task OpenDeleteDialogAsync()
    {
        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, Company!.Id },
            { x => x.CompanyName, Company.Name }
        };

        if (await DialogService.ShowAndWaitAsync("Delete Company", parameters))
            NavigationManager.NavigateTo(AppRoutes.Companies);
    }

    private void NavigateToCompanyApplications()
    {
        NavigationManager.NavigateTo(AppRoutes.ApplicationsForCompany(Company!.Id));
    }
}