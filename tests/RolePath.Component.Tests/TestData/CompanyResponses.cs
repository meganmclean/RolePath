using System;
using RolePath.Application.Companies.Responses;

namespace RolePath.Component.Tests.TestData;

internal static class CompanyResponses
{
    public static CompanyResponse Create(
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