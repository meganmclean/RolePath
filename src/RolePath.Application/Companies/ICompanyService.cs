using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;

namespace RolePath.Application.Companies;

public interface ICompanyService
{
    Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CompanyQuery query, string userId, CancellationToken ct = default);

    Task<CompanyResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default);

    Task<CompanyResponse> CreateAsync(CreateCompanyCommand command, string userId, CancellationToken ct = default);

    Task<CompanyResponse> UpdateAsync(Guid id, UpdateCompanyCommand command, string userId,
        CancellationToken ct = default);

    Task DeleteAsync(Guid id, string userId, CancellationToken ct = default);
}