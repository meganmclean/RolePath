using RolePath.Domain.Entities;

namespace RolePath.Integration.Tests.Infrastructure;

public static class CompanyTestData
{
    public static Company Create(string userId, string name)
    {
        var now = DateTime.UtcNow;

        return new Company
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalisedName = name.ToUpperInvariant(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }
}