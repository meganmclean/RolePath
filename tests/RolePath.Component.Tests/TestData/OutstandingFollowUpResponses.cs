using System;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Component.Tests.TestData;

internal static class OutstandingFollowUpResponses
{
    public static OutstandingFollowUpResponse Create(
        string title,
        Guid? id = null,
        Guid? applicationId = null,
        DateOnly? dueOn = null,
        string jobTitle = "Software Engineer",
        string companyName = "Nike")
    {
        return new OutstandingFollowUpResponse(
            Id: id ?? Guid.NewGuid(),
            JobApplicationId: applicationId ?? Guid.NewGuid(),
            Title: title,
            DueOn: dueOn ?? new DateOnly(2026, 12, 31),
            JobTitle: jobTitle,
            CompanyName: companyName
        );
    }
}