using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;
using RolePath.Web.Components.Shared;

namespace RolePath.Web.Components.Pages.JobApplications;

public partial class JobApplications : ComponentBase
{
    private MudDataGrid<JobApplicationResponse> _grid = null!;
    private string? _search;
    private IReadOnlyCollection<ApplicationStatus> _statuses = [];
    private ArchiveFilter _archived = ArchiveFilter.Active;
    private string? _errorMessage;
    private bool _isLoading = true;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IJobApplicationApiClient ApiClient { get; set; } = default!;

    [Inject]
    protected IApiCallRunner ApiRunner { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    private async Task<GridData<JobApplicationResponse>> LoadServerData(
        GridState<JobApplicationResponse> state, CancellationToken ct = default)
    {
        var sort = state.SortDefinitions.FirstOrDefault();

        var query = new JobApplicationQuery(
            Search: _search,
            Statuses: _statuses.ToArray(),
            Archived: _archived,
            SortBy: MapSortBy(sort?.SortBy),
            Descending: sort?.Descending ?? true,
            PageNumber: state.Page + 1, // grid is 0-based, API is 1-based
            PageSize: state.PageSize);

        var result = await GetPagedAsync(query, ct);

        return new GridData<JobApplicationResponse>
        {
            Items = result.Items,
            TotalItems = result.TotalCount
        };
    }

    private async Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query,
        CancellationToken ct = default)
    {
        _errorMessage = null;
        _isLoading = true;

        try
        {
            var result = await ApiRunner.RunAsync(
                async () => await ApiClient.GetPagedAsync(query, ct),
                "An unexpected error occurred while fetching the job applications. Please try again.", 
                MapApiErrors);

            if (result.Succeeded)
                return result.Value!;
            
            _errorMessage = result.ErrorMessage;
        }
        finally
        {
            _isLoading = false;
            StateHasChanged();
        }
        
        return new PagedResult<JobApplicationResponse>(new List<JobApplicationResponse>(), 1, 20, 0);
    }

    private async Task OnFilterChanged()
    {
        _grid.NavigateTo(0);
        await _grid.ReloadServerData();
    }

    private void OnRowClick(DataGridRowClickEventArgs<JobApplicationResponse> args)
    {
        NavigationManager.NavigateTo($"/applications/{args.Item.Id}");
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

        if (await DialogService.ShowAndWaitAsync<AddEditJobApplicationsDialog>("Edit Job Application", parameters))
            await ReloadAsync();
    }
    
    private async Task OpenDeleteDialogAsync(JobApplicationResponse application)
    {
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, application.Id }
        };

        if (await DialogService.ShowAndWaitAsync<DeleteJobApplicationDialog>("Delete Job Application", parameters))
            await ReloadAsync();
    }

    private async Task ArchiveAsync(JobApplicationResponse application)
    {
        if (application.IsArchived)
            return;

        await ApiClient.ArchiveAsync(application.Id);

        await ReloadAsync();
    }

    private async Task RestoreAsync(JobApplicationResponse application)
    {
        if (!application.IsArchived)
            return;

        await ApiClient.RestoreAsync(application.Id);

        await ReloadAsync();
    }

    private async Task ReloadAsync() => await OnFilterChanged();

    private string? MapApiErrors(ApiException ex)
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
}