using RolePath.Application.Companies.Commands;

namespace RolePath.UnitTests.Application.Companies;

internal static class CompanyCommandFactory
{
    public static CreateCompanyCommand CreateValidCreateCommand() =>
        new(
            Name: "Test Company",
            WebsiteUrl: "https://example.com",
            Location: "Perth",
            Notes: "Test notes");

    public static UpdateCompanyCommand CreateValidUpdateCommand() =>
        new(
            Name: "Test Company",
            WebsiteUrl: "https://example.com",
            Location: "Perth",
            Notes: "Test notes");
}