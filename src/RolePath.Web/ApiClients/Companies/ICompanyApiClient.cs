using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;

namespace RolePath.Web.ApiClients.Companies;

public interface ICompanyApiClient
{
    Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CompanyQuery? query, CancellationToken ct = default);

    Task<CompanyResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<CompanyResponse> CreateAsync(CreateCompanyCommand command, CancellationToken ct = default);

    Task<CompanyResponse> UpdateAsync(Guid id, UpdateCompanyCommand command, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}