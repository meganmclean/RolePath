using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;

namespace RolePath.Web.Components.Pages.Companies;

public partial class CompanyDetails : ComponentBase
{
    private const string DefaultError = "An unexpected error occurred while retrieving the Company. Please try again.";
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

    protected override async Task OnInitializedAsync()
    {
        await GetApplicationAsync();
    }

    private async Task GetApplicationAsync()
    {
        ErrorMessage = string.Empty;
        Company = null;

        var result = await ApiCallRunner.RunAsync(
            () => ApiClient.GetByIdAsync(Id),
            DefaultError,
            MapApiError);

        if (!result.Succeeded)
        {
            ErrorMessage = result.ErrorMessage ?? DefaultError;
            return;
        }

        Company = result.Value;
    }

    private async Task OpenEditDialogAsync()
    {
        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, Company }
        };

        var dialog = await DialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters);

        var result = await dialog.Result;

        if (result is { Canceled: false })
            await GetApplicationAsync();
    }

    private async Task OpenDeleteDialogAsync()
    {
        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, Company!.Id },
            { x => x.CompanyName, Company.Name }
        };

        var dialog = await DialogService.ShowAsync<DeleteCompanyDialog>("Delete Company", parameters);

        var result = await dialog.Result;

        if (result is { Canceled: false })
            NavigationManager.NavigateTo("/companies");
    }

    private string? MapApiError(ApiException ex)
    {
        return ex switch
        {
            { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.CompanyNotFound }
                => "This company no longer exists.",
            _ => null
        };
    }
}