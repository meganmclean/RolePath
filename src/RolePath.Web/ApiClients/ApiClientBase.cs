using System.Net;

namespace RolePath.Web.ApiClients;

public abstract class ApiClientBase
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticatedApiRequestFactory _requestFactory;

    protected ApiClientBase(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory)
    {
        _httpClient = httpClient;
        _requestFactory = requestFactory;
    }

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, object? content = null,
        bool allowNotFound = false, CancellationToken ct = default)
    {
        using var request = await _requestFactory.CreateAsync(method, route, ct);

        if (content is not null)
            request.Content = JsonContent.Create(content, options: ApiJsonOptions.Default);
        
        var response = await _httpClient.SendAsync(request, ct);

        try
        {
            if (allowNotFound && response.StatusCode == HttpStatusCode.NotFound)
                return response;

            await ApiResponseHandler.EnsureSuccessAsync(response, ct);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    protected async Task<T> SendForJsonAsync<T>(HttpMethod method, string route, object? content = null,
        CancellationToken ct = default)
    {
        using var response = await SendAsync(method, route, content, ct: ct);

        return await response.Content.ReadFromJsonAsync<T>(ApiJsonOptions.Default, ct)
               ?? throw new InvalidOperationException($"The API returned an empty {typeof(T).Name} response.");
    }

    protected async Task<T?> SendForJsonOrNullAsync<T>(HttpMethod method, string route, object? content = null,
        CancellationToken ct = default) where T : class
    {
        using var response = await SendAsync(method, route, content, allowNotFound: true, ct: ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        
        return await response.Content.ReadFromJsonAsync<T>(ApiJsonOptions.Default, ct)
            ?? throw new InvalidOperationException($"The API returned an empty {typeof(T).Name} response.");
    }

    protected async Task SendNoContentAsync(HttpMethod method, string route, object? content = null,
        CancellationToken ct = default)
    {
        using var response = await SendAsync(method, route, content, ct: ct);
    }
}