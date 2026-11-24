using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Companies;

namespace RolePath.Web.Components.Pages.Companies;

public partial class Companies
{
    private bool _isLoading;
    private string _errorMessage;
    private IReadOnlyList<CompanyResponse> _companies = [];

    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ILogger<Companies> Logger { get; set; } = default!;
    
    protected override async Task OnInitializedAsync() => await LoadCompaniesAsync();

    private async Task LoadCompaniesAsync()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            _companies = await CompanyApiClient.GetAllAsync();
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            _errorMessage = "You do not have permission to access companies.";
        }
        catch (UnauthorizedAccessException)
        {
            _errorMessage = "Your session is no longer valid. Please sign in again.";
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            _errorMessage = "Your session is no longer valid. Please sign in again.";
        }
        catch (HttpRequestException ex)
        {
            Logger.LogWarning(ex, "Unable to connect to the Company API");
            _errorMessage =
                "Unable to communicate with the server. Please try again.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to load companies");
            _errorMessage =
                "Unable to load companies. Please try again.";
        }
        finally
        {
            _isLoading = false;
        }
    }
    
    private async Task HandleApiErrorAsync(ApiException ex)
    {
        switch (ex.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                _errorMessage = "Your session has expired. Please sign in again.";
                break;
            default:
                Logger.LogWarning("Company API returned {StatusCode}", (int)ex.StatusCode);

                _errorMessage = "Unable to save the company. Please try again.";
                break;
        }
    }

    private async Task AddCompanyAsync()
    {
        var dialog = await DialogService.ShowAsync<AddEditCompanyDialog>("Add Company");

        var result = await dialog.Result;

        if (result is { Canceled: false })
            await LoadCompaniesAsync();
    }

    private async Task EditCompanyAsync(CompanyResponse company)
    {
        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company }
        };

        var dialog = await DialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters);

        var result = await dialog.Result;
        
        if (result is {Canceled: false})
            await LoadCompaniesAsync();
    }

    private async Task DeleteCompanyAsync(CompanyResponse company)
    {
        var parameters = new DialogParameters<DeleteCompanyDialog>
        {
            { x => x.CompanyId, company.Id },
            { x => x.CompanyName, company.Name }
        };

        var dialog = await DialogService.ShowAsync<DeleteCompanyDialog>("Delete Company", parameters);

        var result = await dialog.Result;

        if (result is { Canceled: false })
            await LoadCompaniesAsync();
    }
}