using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;

namespace RolePath.Web.ApiClients.Interviews;

public class InterviewApiClient : ApiClientBase, IInterviewApiClient
{
    private const string ApplicationsRoute = "api/v1/applications";

    private static string CollectionRoute(Guid applicationId) => $"{ApplicationsRoute}/{applicationId}/interviews";
    private static string ItemRoute(Guid applicationId, Guid id) => $"{CollectionRoute(applicationId)}/{id}";

    public InterviewApiClient(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory) : base(httpClient,
        requestFactory)
    {
    }

    public async Task<IReadOnlyList<InterviewResponse>> GetForApplicationAsync(Guid applicationId,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<IReadOnlyList<InterviewResponse>>(HttpMethod.Get, CollectionRoute(applicationId),
            ct: ct);
    }

    public async Task<InterviewResponse> CreateAsync(Guid applicationId, CreateInterviewCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<InterviewResponse>(HttpMethod.Post, CollectionRoute(applicationId), command, ct: ct);
    }

    public async Task<InterviewResponse> UpdateAsync(Guid applicationId, Guid id, UpdateInterviewCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<InterviewResponse>(HttpMethod.Put, ItemRoute(applicationId, id), command, ct: ct);
    }

    public async Task DeleteAsync(Guid applicationId, Guid id, CancellationToken ct = default)
    {
        await SendNoContentAsync(HttpMethod.Delete, ItemRoute(applicationId, id), ct: ct);
    }
}