using RolePath.Application.Companies.Commands;
using RolePath.Domain.Entities;

namespace RolePath.Tests.Shared.TestData;

public static class CompanyCommands
{
    public static CreateCompanyCommand ValidCreate()
    {
        return new CreateCompanyCommand(
            Name: "Lego",
            WebsiteUrl: "https://lego.com",
            Location: "Perth",
            Notes: "Test notes");
    }

    public static UpdateCompanyCommand ValidUpdate()
    {
        return new UpdateCompanyCommand(
            Name: "Nike",
            WebsiteUrl: "https://nike.com",
            Location: "Sydney",
            Notes: "Updated notes");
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