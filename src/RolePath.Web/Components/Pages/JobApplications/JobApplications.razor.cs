using System.Net;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.JobApplications;
using RolePath.Web.Components.JobApplications;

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
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ILogger<JobApplications> Logger { get; set; } = default!;
    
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
            PageNumber: state.Page + 1,   // grid is 0-based, API is 1-based
            PageSize: state.PageSize);

        var result = await GetPagedAsync(query, ct);

        return new GridData<JobApplicationResponse>
        {
            Items = result.Items,
            TotalItems = result.TotalCount
        };
    }

    private async Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query, CancellationToken ct = default)
    {
        _errorMessage = null;
        _isLoading = true;
        
        try
        {
            return await ApiClient.GetPagedAsync(query, ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            _errorMessage = "You do not have permission to access applications.";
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
            StateHasChanged();
        }

        return new PagedResult<JobApplicationResponse>(new List<JobApplicationResponse>(), 1, query.PageSize, 0);
    }

    private async Task OnFilterChanged()
    {
        // back to the first page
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

    private async Task AddApplicationAsync()
    {
        var dialog = await DialogService.ShowAsync<AddEditJobApplicationsDialog>("Add Application");

        var result = await dialog.Result;

        if (result is { Canceled: false })
            await ReloadAsync();
    }

    private async Task EditApplicationAsync(JobApplicationResponse application)
    {
        var parameters = new DialogParameters<AddEditJobApplicationsDialog>
        {
            { x => x.Application, application }
        };
        
        var dialog = await DialogService.ShowAsync<AddEditJobApplicationsDialog>("Edit Application", parameters);

        var result = await dialog.Result;

        if (result is { Canceled: false })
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
    
    private async Task DeleteAsync(JobApplicationResponse application)
    {
        var parameters = new DialogParameters<DeleteJobApplicationDialog>
        {
            { x => x.ApplicationId, application.Id }
        };

        var dialog = await DialogService.ShowAsync<DeleteJobApplicationDialog>("Delete Application", parameters);
        
        var result = await dialog.Result;

        if (result is { Canceled: false })
            await ReloadAsync(); 
    }

    private async Task ReloadAsync() => await OnFilterChanged();
}