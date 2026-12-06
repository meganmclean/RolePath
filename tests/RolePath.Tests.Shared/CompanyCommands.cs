using RolePath.Application.Companies.Commands;
using RolePath.Domain.Entities;

namespace RolePath.Tests.Shared;

public class CompanyCommands
{
    public static CreateCompanyCommand ValidCreate(string userId)
    {
        return new CreateCompanyCommand(
            Name: "Lego",
            WebsiteUrl: "http://www.lego.com",
            Location: "Perth",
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