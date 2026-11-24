using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Queries;

public record JobApplicationQuery(
    string? Search = null,
    ApplicationStatus? Status = null,
    bool? IsArchived = false,
    JobApplicationSortBy SortBy = JobApplicationSortBy.UpdatedAt,
    bool Descending = true,
    int PageNumber = 1,
    int PageSize = 20
);