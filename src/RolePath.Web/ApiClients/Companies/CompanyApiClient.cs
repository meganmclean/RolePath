using System.Net;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;

namespace RolePath.Web.ApiClients.Companies;

public class CompanyApiClient : ICompanyApiClient
{
    private const string CompaniesRoute = "api/v1/companies";
    private readonly HttpClient _httpClient;
    private readonly AuthenticatedApiRequestFactory _requestFactory;


    public CompanyApiClient(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory)
    {
        _httpClient = httpClient;
        _requestFactory = requestFactory;
    }

    public async Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, CompaniesRoute, ct: ct);

        return await response.Content.ReadFromJsonAsync<IReadOnlyList<CompanyResponse>>(ct) ?? [];
    }

    public async Task<CompanyResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"{CompaniesRoute}/{id}", allowNotFound: true, ct: ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        return await ReadCompanyAsync(response, ct);
    }

    public async Task<CompanyResponse> CreateAsync(CreateCompanyCommand command, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post, CompaniesRoute, command, ct: ct);

        return await ReadCompanyAsync(response, ct);
    }

    public async Task<CompanyResponse> UpdateAsync(Guid id, UpdateCompanyCommand command,
        CancellationToken ct = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put, $"{CompaniesRoute}/{id}", command, ct: ct);

        return await ReadCompanyAsync(response, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete, $"{CompaniesRoute}/{id}", ct: ct);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, object? content = null,
        bool allowNotFound = false, CancellationToken ct = default)
    {
        using var request = await _requestFactory.CreateAsync(method, route, ct);

        if (content is not null)
            request.Content = JsonContent.Create(content);

        var response = await _httpClient.SendAsync(request, ct);

        if (response.IsSuccessStatusCode || (allowNotFound && response.StatusCode == HttpStatusCode.NotFound))
            return response;

        try
        {
            if (!response.IsSuccessStatusCode && !(allowNotFound && response.StatusCode == HttpStatusCode.NotFound))
                await ApiResponseHandler.EnsureSuccessAsync(response, ct);
            
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static async Task<CompanyResponse> ReadCompanyAsync(HttpResponseMessage response,
        CancellationToken ct = default)
    {
        return await response.Content.ReadFromJsonAsync<CompanyResponse>(ct)
               ?? throw new InvalidOperationException("The API returned an empty company response.");
    }
}