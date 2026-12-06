using RolePath.Application.Companies.Commands;
using RolePath.Domain.Entities;

namespace RolePath.Tests.Shared;

public static class CompanyCommands
{
    public static CreateCompanyCommand ValidCreate()
    {
        return new CreateCompanyCommand(
            Name: "Lego",
            WebsiteUrl: null,
            Location: null,
            Notes: null);
    }
    
    public static UpdateCompanyCommand UpdateFor(Company company)
    {
        return new UpdateCompanyCommand(
            Name: company.Name,
            WebsiteUrl: company.WebsiteUrl,
            Location: company.Location,
            Notes: company.Notes);
    }
}