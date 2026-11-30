using Microsoft.AspNetCore.Mvc;
using RolePath.Application.JobApplications.Queries;
using RolePath.Domain.Enums;

namespace RolePath.Api.Requests;

public record JobApplicationQueryRequest(
    Guid? CompanyId = null,
    string? Search = null,
    [FromQuery] ApplicationStatus[]? Statuses = null,
    ArchiveFilter Archived = ArchiveFilter.Active,
    JobApplicationSortBy SortBy = JobApplicationSortBy.UpdatedAt,
    bool Descending = true,
    int PageNumber = 1,
    int PageSize = 20)
{
    public JobApplicationQuery ToQuery() => new(CompanyId, Search, Statuses, Archived, SortBy, Descending, PageNumber, PageSize);
}