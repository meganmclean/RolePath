using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Companies;

public partial class DeleteCompanyDialog : FormDialogBase
{
    private bool _isDeleting;

    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Inject]
    private ILogger<DeleteCompanyDialog> Logger { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Guid CompanyId { get; set; }

    [Parameter]
    [EditorRequired]
    public string CompanyName { get; set; }
    
    private async Task DeleteAsync()
    {
        if (_isDeleting)
            return;

        _isDeleting = true;
        
        try
        {
            await RunApiAsync(async () => await CompanyApiClient.DeleteAsync(CompanyId));
            MudDialog.Close(DialogResult.Ok(true));
        }
        finally
        {
            _isDeleting = false;
        }
    }
    
    protected override string? MapApiError(ApiException ex)
    {
        return ex switch
        {
            { StatusCode: HttpStatusCode.Conflict, Code: ApiErrorCodes.CompanyHasApplications }
                => "This company is linked to one or more job applications. To delete it, you must first delete or reassign those applications to another company.",
            { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.CompanyNotFound } =>
                "This company no longer exists.",
            { StatusCode: HttpStatusCode.Conflict } => ApiMessages.ConcurrencyConflict,
            { StatusCode: HttpStatusCode.NotFound } => "This company no longer exists.",
            _ => null
        };
    }

    private void Cancel() => MudDialog.Cancel();
}