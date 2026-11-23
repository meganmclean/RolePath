using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications;

public record JobApplicationQuery(
    string? Search,
    ApplicationStatus? Status = null,
    bool? IsArchived = false,
    JobApplicationSortBy SortBy = JobApplicationSortBy.UpdatedAt,
    bool Descending = true,
    int pageNumber = 1,
    int pageSize = 20
);
    
public enum JobApplicationSortBy
{
    UpdatedAt,
    AppliedOn,
    CompanyName,
    JobTitle
}

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount
);