using Riok.Mapperly.Abstractions;
using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Mappings;

[Mapper]
public static partial class InterviewMapper
{
    [MapperIgnoreSource(nameof(Interview.JobApplication))]
    public static partial InterviewResponse ToResponse(Interview interview);

    public static partial IQueryable<InterviewResponse> ProjectToResponse(this IQueryable<Interview> interviews);

    [MapperIgnoreTarget(nameof(Interview.Id))]
    [MapperIgnoreTarget(nameof(Interview.JobApplication))]
    [MapperIgnoreTarget(nameof(Interview.Status))]
    [MapperIgnoreTarget(nameof(Interview.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(Interview.UpdatedAtUtc))]
    public static partial Interview CreateCommandToEntity(CreateInterviewCommand command, Guid jobApplicationId);

    [MapperIgnoreTarget(nameof(Interview.Id))]
    [MapperIgnoreTarget(nameof(Interview.JobApplicationId))]
    [MapperIgnoreTarget(nameof(Interview.JobApplication))]
    [MapperIgnoreTarget(nameof(Interview.CreatedAtUtc))]
    [MapperIgnoreTarget(nameof(Interview.UpdatedAtUtc))]
    public static partial void ApplyUpdate(UpdateInterviewCommand command, Interview interview);
}