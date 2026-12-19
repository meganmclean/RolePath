using RolePath.Application.Companies;
using RolePath.Domain.Entities;

namespace RolePath.Tests.Shared.TestData;

public static class TestCompany
{
    public static Company Create(
        string userId,
        string name = "Lego")
    {
        var timestamp = DateTime.UtcNow;
        return new Company
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalisedName = CompanyNameNormaliser.Normalise(name),
            WebsiteUrl = null,
            Location = null,
            Notes = null,
            CreatedAtUtc = timestamp,
            UpdatedAtUtc = timestamp
        };
    }
}