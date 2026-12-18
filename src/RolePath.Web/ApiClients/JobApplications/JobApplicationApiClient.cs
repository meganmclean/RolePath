using Microsoft.AspNetCore.WebUtilities;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;

namespace RolePath.Web.ApiClients.JobApplications;

public class JobApplicationApiClient : ApiClientBase, IJobApplicationApiClient
{
    private const string ApplicationsRoute = "api/v1/applications";

    private static string ItemRoute(Guid id) => $"{ApplicationsRoute}/{id}";
    private static string ActionRoute(Guid id, string action) => $"{ItemRoute(id)}/{action}";

    public JobApplicationApiClient(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory) : base(
        httpClient, requestFactory)
    {
    }

    public async Task<PagedResult<JobApplicationResponse>> GetPagedAsync(JobApplicationQuery query,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<PagedResult<JobApplicationResponse>>(HttpMethod.Get, BuildQueryUrl(query),
            ct: ct);
    }

    public async Task<JobApplicationResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Get, ItemRoute(id), ct: ct);
    }

    public async Task<IReadOnlyList<BoardCardResponse>> GetBoardAsync(CancellationToken ct = default)
    {
        return await SendForJsonAsync<IReadOnlyList<BoardCardResponse>>(HttpMethod.Get, $"{ApplicationsRoute}/board", ct: ct);
    }

    public async Task<JobApplicationResponse> CreateAsync(CreateJobApplicationCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Post, ApplicationsRoute, command, ct);
    }

    public async Task<JobApplicationResponse> UpdateAsync(Guid id, UpdateJobApplicationCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Put, ItemRoute(id), command, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await SendNoContentAsync(HttpMethod.Delete, ItemRoute(id), ct: ct);
    }

    public async Task<JobApplicationResponse> ArchiveAsync(Guid id, CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Post, ActionRoute(id, "archive"), ct: ct);
    }

    public async Task<JobApplicationResponse> RestoreAsync(Guid id, CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Post, ActionRoute(id, "restore"), ct: ct);
    }

    public async Task<JobApplicationResponse> ChangeStatusAsync(Guid id, ChangeJobApplicationStatusCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<JobApplicationResponse>(HttpMethod.Post, ActionRoute(id, "status"), command,
            ct);
    }

    public async Task<IReadOnlyList<StatusHistoryEntryResponse>> GetStatusHistoryAsync(Guid id,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<IReadOnlyList<StatusHistoryEntryResponse>>(HttpMethod.Get,
            ActionRoute(id, "history"), ct: ct);
    }

    private static string BuildQueryUrl(JobApplicationQuery query)
    {
        var parameters = new List<KeyValuePair<string, string?>>
        {
            KeyValuePair.Create<string, string?>("CompanyId", query.CompanyId?.ToString()),
            KeyValuePair.Create<string, string?>("Archived", query.Archived.ToString()),
            KeyValuePair.Create<string, string?>("SortBy", query.SortBy.ToString()),
            KeyValuePair.Create<string, string?>("Descending", query.Descending.ToString()),
            KeyValuePair.Create<string, string?>("PageNumber", query.PageNumber.ToString()),
            KeyValuePair.Create<string, string?>("PageSize", query.PageSize.ToString())
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
            parameters.Add(KeyValuePair.Create<string, string?>("Search", query.Search));

        if (query.Statuses is { Count: > 0 })
            parameters.AddRange(query.Statuses
                .Select(status => KeyValuePair.Create<string, string?>("Statuses", status.ToString())));

        return QueryHelpers.AddQueryString(ApplicationsRoute, parameters);
    }
}