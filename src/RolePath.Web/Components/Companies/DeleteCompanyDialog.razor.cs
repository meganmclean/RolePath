using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Companies;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;

namespace RolePath.Web.Components.Companies;

public partial class DeleteCompanyDialog : ComponentBase
{
    private bool _isDeleting;
    private string? _errorMessage;
    
    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private ILogger<DeleteCompanyDialog> Logger { get; set; } = default!;

    [CascadingParameter]
    private IMudDialogInstance MudDialog { get; set; } = default!;
    
    [Parameter, EditorRequired]
    public Guid CompanyId { get; set; }
    
    [Parameter, EditorRequired]
    public string CompanyName { get; set; }
    
    private async Task DeleteAsync()
    {
        if (_isDeleting)
            return;
        
        _isDeleting = true;
        _errorMessage = null;

        try
        {
            await CompanyApiClient.DeleteAsync(CompanyId);
            MudDialog.Close(DialogResult.Ok(true));
        }
        catch (ApiException ex)
        {
            _errorMessage = ex.StatusCode switch
            {
                HttpStatusCode.Conflict when ex.Code == "company_has_applications"
                    => "This company cannot be deleted because it has associated job applications.",
                HttpStatusCode.NotFound => "This company no longer exists.",
                HttpStatusCode.Unauthorized => "Your session is no longer valid. Please sign in again.",
                _ => "Unable to delete the company. Please try again."
            };
        }
        catch (UnauthorizedAccessException)
        {
            _errorMessage = "Your session is no longer valid. Please sign in again.";
        }
        catch (HttpRequestException ex)
        {
            Logger.LogWarning(ex, "Unable to communicate with the Company API");

            _errorMessage = "Unable to connect to the server. Please try again.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to delete company with ID {CompanyId}", CompanyId);

            _errorMessage = "An unexpected error occurred while deleting the company.";
        }
        finally
        {
            _isDeleting = false;
        }
    }
    
    private void Cancel() => MudDialog.Cancel();
}