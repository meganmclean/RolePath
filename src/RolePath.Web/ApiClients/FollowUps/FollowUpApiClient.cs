using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Web.ApiClients.FollowUps;

public class FollowUpApiClient : ApiClientBase, IFollowUpApiClient
{
    private const string ApplicationsRoute = "api/v1/applications";
    private const string OutstandingRoute = "api/v1/follow-ups/outstanding";

    private static string CollectionRoute(Guid applicationId) => $"{ApplicationsRoute}/{applicationId}/follow-ups";
    private static string ItemRoute(Guid applicationId, Guid id) => $"{CollectionRoute(applicationId)}/{id}";

    private static string ActionRoute(Guid applicationId, Guid id, string action) =>
        $"{ItemRoute(applicationId, id)}/{action}";

    public FollowUpApiClient(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory) : base(httpClient,
        requestFactory)
    {
    }

    public async Task<IReadOnlyList<FollowUpResponse>> GetForApplicationAsync(Guid applicationId,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<IReadOnlyList<FollowUpResponse>>(HttpMethod.Get, CollectionRoute(applicationId),
            ct: ct);
    }

    public async Task<FollowUpResponse> CreateAsync(Guid applicationId, CreateFollowUpCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<FollowUpResponse>(HttpMethod.Post, CollectionRoute(applicationId), command,
            ct: ct);
    }

    public async Task<FollowUpResponse> UpdateAsync(Guid applicationId, Guid id, UpdateFollowUpCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<FollowUpResponse>(HttpMethod.Put, ItemRoute(applicationId, id), command, ct: ct);
    }

    public async Task DeleteAsync(Guid applicationId, Guid id, CancellationToken ct = default)
    {
        await SendNoContentAsync(HttpMethod.Delete, ItemRoute(applicationId, id), ct: ct);
    }

    public async Task<FollowUpResponse> CompleteAsync(Guid applicationId, Guid id, CancellationToken ct = default)
    {
        return await SendForJsonAsync<FollowUpResponse>(HttpMethod.Post, ActionRoute(applicationId, id, "complete"),
            ct: ct);
    }

    public async Task<FollowUpResponse> ReopenAsync(Guid applicationId, Guid id, CancellationToken ct = default)
    {
        return await SendForJsonAsync<FollowUpResponse>(HttpMethod.Post, ActionRoute(applicationId, id, "reopen"),
            ct: ct);
    }

    public async Task<OutstandingFollowUpsResponse> GetOutstandingFollowUpsAsync(CancellationToken ct = default)
    {
        return await SendForJsonAsync<OutstandingFollowUpsResponse>(HttpMethod.Get, OutstandingRoute, ct: ct);
    }
}