using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Identity;

namespace RolePath.Api.Tests.Helpers;

internal static class TestDataFactory
{
    public static ApplicationUser CreateTestUser(string email = "user@example.com") =>
        new()
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };

    public static Company CreateCompany(string userId, string name)
    {
        var now = DateTime.UtcNow;

        return new Company
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalisedName = name.Trim().ToUpperInvariant(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public static JobApplication CreateJobApplication(string userId, Guid companyId)
    {
        return new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CompanyId = companyId,
            JobTitle = "Software Developer",
            SalaryPeriod = SalaryPeriod.Hourly,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-1),
            UpdatedAtUtc = DateTime.UtcNow.AddDays(-0.5),
            Version = Guid.NewGuid(),
        };
    }
}