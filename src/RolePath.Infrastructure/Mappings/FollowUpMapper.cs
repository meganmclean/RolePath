using Riok.Mapperly.Abstractions;
using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Mappings;

[Mapper]
public static partial class FollowUpMapper
{
    [MapperIgnoreSource(nameof(FollowUp.JobApplication))]
    public static partial FollowUpResponse ToResponse(FollowUp followUp);

    public static partial IQueryable<FollowUpResponse> ProjectToResponse(this IQueryable<FollowUp> followUps);

    [MapperIgnoreTarget(nameof(FollowUp.Id))]
    [MapperIgnoreTarget(nameof(FollowUp.JobApplication))]
    [MapperIgnoreTarget(nameof(FollowUp.CompletedAtUtc))]
    [MapperIgnoreTarget(nameof(FollowUp.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(FollowUp.UpdatedAtUtc))]
    [MapProperty(nameof(CreateFollowUpCommand.Title), nameof(FollowUp.Title), Use = nameof(TrimTitle))]
    public static partial FollowUp CreateCommandToEntity(CreateFollowUpCommand command, Guid jobApplicationId);

    [MapperIgnoreTarget(nameof(FollowUp.Id))]
    [MapperIgnoreTarget(nameof(FollowUp.JobApplicationId))]
    [MapperIgnoreTarget(nameof(FollowUp.JobApplication))]
    [MapperIgnoreTarget(nameof(FollowUp.CompletedAtUtc))]
    [MapperIgnoreTarget(nameof(FollowUp.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(FollowUp.UpdatedAtUtc))]
    [MapProperty(nameof(UpdateFollowUpCommand.Title), nameof(FollowUp.Title), Use = nameof(TrimTitle))]
    public static partial void ApplyUpdate(UpdateFollowUpCommand command, FollowUp followUp);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty("JobApplication.JobTitle", nameof(OutstandingFollowUpResponse.JobTitle))]
    [MapProperty("JobApplication.Company.Name", nameof(OutstandingFollowUpResponse.CompanyName))]
    private static partial OutstandingFollowUpResponse ToOutstandingItem(FollowUp followUp);

    public static partial IQueryable<OutstandingFollowUpResponse> ProjectToOutstanding(
        this IQueryable<FollowUp> followUps);

    [UserMapping(Default = false)]
    private static string TrimTitle(string title) => title.Trim();
}