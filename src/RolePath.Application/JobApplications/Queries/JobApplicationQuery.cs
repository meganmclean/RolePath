using RolePath.Application.Common.Pagination;
using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Queries;

public record JobApplicationQuery(
    Guid? CompanyId = null,
    string? Search = null,
    IReadOnlyList<ApplicationStatus>? Statuses = null,
    ArchiveFilter Archived = ArchiveFilter.Active,
    JobApplicationSortBy SortBy = JobApplicationSortBy.UpdatedAt,
    bool Descending = true,
    int PageNumber = 1,
    int PageSize = PageSizes.Default
        
);

public enum ArchiveFilter {Active = 0, Archived = 1, All = 2}