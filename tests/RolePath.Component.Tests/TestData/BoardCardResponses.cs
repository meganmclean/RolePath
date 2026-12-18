using System;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Enums;

namespace RolePath.Component.Tests.TestData;

internal static class BoardCardResponses
{
    public static BoardCardResponse Create(Guid? id = null, string companyName = "Lego",
        string jobTitle = "Software Developer", ApplicationStatus status = ApplicationStatus.Interested,
        DateOnly? appliedOn = null, Guid? version = null)
    {
        var createdAt = DateTime.UtcNow.AddDays(-1);
        var updatedAt = DateTime.UtcNow.AddDays(-0.5);

        return new BoardCardResponse(
            Id: id ?? Guid.NewGuid(),
            CompanyName: companyName,
            JobTitle: jobTitle,
            Status: status,
            CreatedAtUtc: createdAt,
            AppliedOn: appliedOn,
            UpdatedAtUtc: updatedAt,
            Version: version ?? Guid.NewGuid());
    }
}