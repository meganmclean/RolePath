using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;
using RolePath.Web.Components.Shared;
using RolePath.Web.Routing;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class JobApplications : DataGridPageBase
{
    private const string DefaultErrorMessage = "An unexpected error occurred while fetching the job applications. Please try again.";
    private MudDataGrid<JobApplicationResponse>? _grid = null!;
    private string? _search;
    private IReadOnlyCollection<ApplicationStatus> _statuses = [];
    private ArchiveFilter _archived = ArchiveFilter.Active;
    private Guid? _previousCompanyId;
    
    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "companyId")]
    public Guid? CompanyId { get; set; }


    protected override async Task OnParametersSetAsync()
    {
        if(CompanyId == _previousCompanyId)
            return;

        _previousCompanyId = CompanyId;

        await ReloadAsync();
    }

    private async Task<GridData<JobApplicationResponse>> LoadServerData(
        GridState<JobApplicationResponse> state, CancellationToken ct = default)
    {
        var sort = state.SortDefinitions.FirstOrDefault();

        var query = new JobApplicationQuery(
            CompanyId: CompanyId,
            Search: _search,
            Statuses: _statuses.ToArray(),
            Archived: _archived,
            SortBy: MapSortBy(sort?.SortBy),
            Descending: sort?.Descending ?? true,
            PageNumber: state.Page + 1, // grid is 0-based, API is 1-based
            PageSize: state.PageSize);

        var result = await LoadAsync(
            () => ApiClient.GetPagedAsync(query, ct),
            DefaultErrorMessage, ct);

        return new GridData<JobApplicationResponse>
        {
            Items = result.Value?.Items ?? [],
            TotalItems = result.Value?.TotalCount ?? 0
        };
    }

    private async Task OnFilterChanged()
    {
        if(_grid is not null)
        {
            _grid.NavigateTo(0);
            await _grid.ReloadServerData();
        }
    }
    
    private async Task ReloadAsync() => await OnFilterChanged();

    private void OnRowClick(DataGridRowClickEventArgs<JobApplicationResponse> args)
    {
        NavigationManager.NavigateTo(AppRoutes.Application(args.Item.Id));
    }

    private static JobApplicationSortBy MapSortBy(string? column) => column switch
    {
        nameof(JobApplicationResponse.CompanyName) => JobApplicationSortBy.CompanyName,
        nameof(JobApplicationResponse.Status) => JobApplicationSortBy.Status,
        nameof(JobApplicationResponse.AppliedOn) => JobApplicationSortBy.AppliedOn,
        nameof(JobApplicationResponse.JobTitle) => JobApplicationSortBy.JobTitle,
        _ => JobApplicationSortBy.UpdatedAt
    };

    private async Task OpenAddDialogAsync()
    {
        if (await DialogService.ShowAndWaitAsync<AddEditJobApplicationsDialog>("Add Job Application"))
            await ReloadAsync();
    }

    private async Task OpenEditDialogAsync(JobApplicationResponse application)
    {
        var parameters = new DialogParameters<AddEditJobApplicationsDialog>
        {
            { x => x.Application, application }
        };

        if (await DialogService.ShowAndWaitAsync("Edit Job Application", parameters))
            await ReloadAsync();
    }
    
    private async Task OpenDeleteDialogAsync(JobApplicationResponse application)
    {
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, application.Id }
        };

        if (await DialogService.ShowAndWaitAsync("Delete Job Application", parameters))
            await ReloadAsync();
    }

    private async Task ArchiveAsync(JobApplicationResponse application)
    {
        if (application.IsArchived)
            return;

        await PerformAsync(
            () => ApiClient.ArchiveAsync(application.Id),
            "Unable to archive the job application. Please try again.");

        await ReloadAsync();
    }

    private async Task RestoreAsync(JobApplicationResponse application)
    {
        if (!application.IsArchived)
            return;

        await PerformAsync(
            () => ApiClient.RestoreAsync(application.Id),
            "Unable to restore the job application. Please try again.");

        await ReloadAsync();
    }

    protected override string? MapApiError(ApiException ex)
    {
        return ex switch
        {
            { StatusCode: HttpStatusCode.NotFound, Code: ApiErrorCodes.JobApplicationNotFound }
                => "This job application no longer exists.",
            { StatusCode: HttpStatusCode.Forbidden } => ApiMessages.Forbidden,
            { StatusCode: HttpStatusCode.Unauthorized } => ApiMessages.SessionExpired,
            _ => null
        };
    }

    private async Task ClearFiltersAsync()
    {
        _search = null;
        _statuses = new List<ApplicationStatus>();
        _archived = ArchiveFilter.Active;

        if (CompanyId.HasValue)
        {
            NavigationManager.NavigateTo("/applications");
            return;
        }

        await OnFilterChanged();
    }
}