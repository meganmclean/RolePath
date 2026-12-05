using Microsoft.AspNetCore.WebUtilities;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;

namespace RolePath.Web.ApiClients.Companies;

public class CompanyApiClient : ApiClientBase, ICompanyApiClient
{
    private const string CompaniesRoute = "api/v1/companies";

    public CompanyApiClient(HttpClient httpClient, AuthenticatedApiRequestFactory requestFactory) : base(httpClient, requestFactory)
    {
    }

    public async Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CompanyQuery? query, CancellationToken ct = default)
    {
        return await SendForJsonAsync<IReadOnlyList<CompanyResponse>>(HttpMethod.Get, BuildQueryUrl(query), ct: ct);
    }

    public async Task<CompanyResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await SendForJsonOrNullAsync<CompanyResponse>(HttpMethod.Get, $"{CompaniesRoute}/{id}", ct: ct);
    }

    public async Task<CompanyResponse> CreateAsync(CreateCompanyCommand command, CancellationToken ct = default)
    {
        return await SendForJsonAsync<CompanyResponse>(HttpMethod.Post, CompaniesRoute, command, ct);
    }

    public async Task<CompanyResponse> UpdateAsync(Guid id, UpdateCompanyCommand command,
        CancellationToken ct = default)
    {
        return await SendForJsonAsync<CompanyResponse>(HttpMethod.Put, $"{CompaniesRoute}/{id}", command, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await SendNoContentAsync(HttpMethod.Delete, $"{CompaniesRoute}/{id}", ct: ct);
    }
    
    private static string BuildQueryUrl(CompanyQuery? query) =>
        string.IsNullOrWhiteSpace(query?.Search)
            ? CompaniesRoute
            : QueryHelpers.AddQueryString(CompaniesRoute, "Search", query.Search);
}