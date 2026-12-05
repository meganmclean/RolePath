using Riok.Mapperly.Abstractions;
using RolePath.Application.Companies.Responses;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Mappings;

[Mapper]
public static partial class CompanyMapper
{
    // Internal and relationship data that must never appear in a response.
    [MapperIgnoreSource(nameof(Company.UserId))]
    [MapperIgnoreSource(nameof(Company.NormalisedName))]
    [MapperIgnoreSource(nameof(Company.JobApplications))]
    public static partial CompanyResponse ToResponse(Company company);

    public static partial IQueryable<CompanyResponse> ProjectToResponse(this IQueryable<Company> companies);

}