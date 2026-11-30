using System;
using RolePath.Application.Companies.Responses;

namespace RolePath.Component.Tests.Infrastructure;

public static class CompanyTestData
{
    public static CompanyResponse CreateResponse(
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