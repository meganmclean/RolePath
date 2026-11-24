using System;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Responses;

namespace RolePath.Component.Tests.TestInfrastructure;

public static class CompanyTestData
{
    public static CompanyResponse CreateCompanyResponse(
        string name = "Lego",
        string? websiteUrl = "https://lego.com",
        string? location = "Sydney",
        string? notes = "My prospective employer")
    {
        return new CompanyResponse(
            Id: Guid.NewGuid(),
            Name: name,
            WebsiteUrl: websiteUrl,
            Location: location,
            Notes: notes,
            CreatedAtUtc: DateTime.UtcNow,
            UpdatedAtUtc: DateTime.UtcNow);
    }
}