using Riok.Mapperly.Abstractions;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Mappings;

[Mapper]
public static partial class JobApplicationMapper
{
    [MapProperty(nameof(JobApplication.ApplicationStatus), nameof(JobApplicationResponse.Status))]
    [MapProperty("Company.Name", nameof(JobApplicationResponse.CompanyName))]
    [MapperIgnoreSource(nameof(JobApplication.UserId))]
    [MapperIgnoreSource(nameof(JobApplication.StatusHistory))]
    [MapperIgnoreSource(nameof(JobApplication.Interviews))]
    [MapperIgnoreSource(nameof(JobApplication.FollowUps))]
    [MapperIgnoreTarget(nameof(BoardCardResponse.AllowedNextStatuses))]
    public static partial JobApplicationResponse ToResponse(JobApplication application);

    public static partial IQueryable<JobApplicationResponse> ProjectToResponse(
        this IQueryable<JobApplication> applications);

    // Ignore the properties that need to be managed directly by the service.
    [MapperIgnoreTarget(nameof(JobApplication.Id))]
    [MapperIgnoreTarget(nameof(JobApplication.UserId))]
    [MapperIgnoreTarget(nameof(JobApplication.Company))]
    [MapperIgnoreTarget(nameof(JobApplication.ApplicationStatus))]
    [MapperIgnoreTarget(nameof(JobApplication.IsArchived))]
    [MapperIgnoreTarget(nameof(JobApplication.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(JobApplication.UpdatedAtUtc))]
    [MapperIgnoreTarget(nameof(JobApplication.Version))]
    [MapperIgnoreTarget(nameof(JobApplication.StatusHistory))]
    [MapperIgnoreTarget(nameof(JobApplication.Interviews))]
    [MapperIgnoreTarget(nameof(JobApplication.FollowUps))]
    public static partial JobApplication CreateCommandToEntity(
        CreateJobApplicationCommand command);

    [MapperIgnoreTarget(nameof(JobApplication.Id))]
    [MapperIgnoreTarget(nameof(JobApplication.UserId))]
    [MapperIgnoreTarget(nameof(JobApplication.Company))]
    [MapperIgnoreTarget(nameof(JobApplication.ApplicationStatus))]
    [MapperIgnoreTarget(nameof(JobApplication.IsArchived))]
    [MapperIgnoreTarget(nameof(JobApplication.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(JobApplication.UpdatedAtUtc))]
    [MapperIgnoreTarget(nameof(JobApplication.Version))]
    [MapperIgnoreTarget(nameof(JobApplication.StatusHistory))]
    [MapperIgnoreTarget(nameof(JobApplication.Interviews))]
    [MapperIgnoreTarget(nameof(JobApplication.FollowUps))]
    [MapperIgnoreSource(nameof(UpdateJobApplicationCommand.Version))]
    public static partial void ApplyUpdate(
        UpdateJobApplicationCommand command,
        JobApplication application);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty(nameof(JobApplication.ApplicationStatus),  nameof(JobApplicationResponse.Status))]
    [MapProperty("Company.Name", nameof(BoardCardResponse.CompanyName))]
    [MapperIgnoreTarget(nameof(BoardCardResponse.AllowedNextStatuses))]
    private static partial BoardCardResponse ToBoardCard(JobApplication jobApplication);
    
    public static partial IQueryable<BoardCardResponse> ProjectToBoardCard(this IQueryable<JobApplication> applications);
}