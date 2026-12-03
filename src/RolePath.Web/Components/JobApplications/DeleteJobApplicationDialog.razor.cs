using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.JobApplications;

public partial class DeleteJobApplicationDialog : FormDialogBase
{
    private bool _isDeleting;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Parameter]
    public Guid ApplicationId { get; set; }

    private async Task DeleteAsync()
    {
        if (_isDeleting)
            return;

        _isDeleting = true;
        

        try
        {
            var result = await RunApiAsync(async () => await ApiClient.DeleteAsync(ApplicationId));
            
            if(result.Succeeded)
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
            { StatusCode: HttpStatusCode.Conflict } => ApiMessages.ConcurrencyConflict,
            { StatusCode: HttpStatusCode.NotFound } => "This job application no longer exists.",
            _ => null
        };
    }

    private void Cancel() => MudDialog.Cancel();
}