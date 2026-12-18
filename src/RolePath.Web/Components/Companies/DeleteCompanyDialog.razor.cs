using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Companies;

public partial class DeleteCompanyDialog : FormDialogBase
{
    private bool _isDeleting;

    [Inject]
    private ICompanyApiClient CompanyApiClient { get; set; } = default!;

    [Parameter]
    public Guid CompanyId { get; set; }

    [Parameter, EditorRequired]
    public string CompanyName { get; set; } = default!;

    private async Task DeleteAsync()
    {
        if (_isDeleting)
            return;

        _isDeleting = true;

        try
        {
            var result = await RunApiAsync(() => CompanyApiClient.DeleteAsync(CompanyId));

            if (result.Succeeded)
                MudDialog.Close(DialogResult.Ok(true));
        }
        finally
        {
            _isDeleting = false;
        }
    }

    private void Cancel() => MudDialog.Cancel();
}