using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.Web.Components.JobApplications;

public partial class DeleteJobApplicationDialog : ComponentBase
{
    private bool _isDeleting;
    private string? _errorMessage;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Inject]
    private ILogger<DeleteJobApplicationDialog> Logger { get; set; } = default!;

    [CascadingParameter]
    private IMudDialogInstance MudDialog { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Guid ApplicationId { get; set; }

    private async Task DeleteAsync()
    {
        if (_isDeleting)
            return;

        _isDeleting = true;
        _errorMessage = null;

        try
        {
            await ApiClient.DeleteAsync(ApplicationId);
            MudDialog.Close(DialogResult.Ok(true));
        }
        catch (ApiException ex)
        {
            _errorMessage = ex.StatusCode switch
            {
                HttpStatusCode.NotFound => "This job application no longer exists.",
                HttpStatusCode.Unauthorized => "Your session is no longer valid. Please sign in again.",
                _ => "Unable to delete the job application. Please try again."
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
            Logger.LogError(ex, "Failed to delete job application with ID {ApplicationId}", ApplicationId);

            _errorMessage = "An unexpected error occurred while deleting the company.";
        }
        finally
        {
            _isDeleting = false;
        }
    }

    private void Cancel() => MudDialog.Cancel();
}