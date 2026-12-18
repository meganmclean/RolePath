using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using RolePath.Api.Authentication;
using RolePath.Api.Filters;
using RolePath.Api.Requests;
using RolePath.Application.Common.Pagination;
using RolePath.Application.JobApplications;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;

namespace RolePath.Api.Endpoints;

public static class JobApplicationEndpoints
{
    private const string BaseRoute = "/api/v1/applications";

    public static IEndpointRouteBuilder MapJobApplicationEndpoints(this IEndpointRouteBuilder app)
    {
        var applications = app.MapGroup(BaseRoute)
            .RequireAuthorization()
            .WithTags("Job Applications");

        applications.MapGet("",
                async Task<Results<Ok<PagedResult<JobApplicationResponse>>, ValidationProblem>> (
                    [AsParameters] JobApplicationQueryRequest request, IValidator<JobApplicationQuery> validator,
                    IJobApplicationService applicationService, ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var query = request.ToQuery();

                    var validation = await validator.ValidateAsync(query, ct);

                    if (!validation.IsValid)
                    {
                        return TypedResults.ValidationProblem(validation.ToDictionary());
                    }

                    var response = await applicationService.GetPagedAsync(query, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("GetPagedJobApplications");

        applications.MapGet("{id:guid}",
                async Task<Ok<JobApplicationResponse>> (Guid id, IJobApplicationService service,
                    ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.GetByIdAsync(id, user.GetUserId(), ct);

                    if (response is null)
                        throw new JobApplicationNotFoundException();

                    return TypedResults.Ok(response);
                })
            .WithName("GetJobApplicationById")
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapGet("{id:guid}/history", async Task<Ok<IReadOnlyList<StatusHistoryEntryResponse>>> (
                Guid id, IJobApplicationService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var history = await service.GetStatusHistoryAsync(id, user.GetUserId(), ct);

                if (history is null)
                    throw new JobApplicationNotFoundException();

                return TypedResults.Ok(history);
            })
            .WithName("GetJobApplicationStatusHistory")
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapGet("board",
                async Task<Ok<IReadOnlyList<BoardCardResponse>>> (IJobApplicationService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var board = await service.GetBoardAsync(user.GetUserId(), ct);

                    return TypedResults.Ok(board);
                })
            .WithName("GetJobApplicationBoard");

        applications.MapPost("",
                async Task<CreatedAtRoute<JobApplicationResponse>> (CreateJobApplicationCommand command,
                    IJobApplicationService service, ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.CreateAsync(command, user.GetUserId(), ct);

                    return TypedResults.CreatedAtRoute(response, "GetJobApplicationById", new { id = response.Id });
                })
            .WithName("CreateJobApplication")
            .AddEndpointFilter<ValidationFilter<CreateJobApplicationCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapPut("{id:guid}",
                async Task<Ok<JobApplicationResponse>> (Guid id, UpdateJobApplicationCommand command,
                    IJobApplicationService service, ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.UpdateAsync(id, command, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("UpdateJobApplication")
            .AddEndpointFilter<ValidationFilter<UpdateJobApplicationCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        applications.MapDelete("{id:guid}",
                async Task<NoContent> (Guid id, IJobApplicationService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    await service.DeleteAsync(id, user.GetUserId(), ct);

                    return TypedResults.NoContent();
                })
            .WithName("DeleteJobApplication")
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapPost("{id:guid}/status", async Task<Ok<JobApplicationResponse>> (
                Guid id, ChangeJobApplicationStatusCommand command, IJobApplicationService service,
                ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.ChangeStatusAsync(id, command, user.GetUserId(), ct);

                return TypedResults.Ok(response);
            })
            .WithName("ChangeJobApplicationStatus")
            .AddEndpointFilter<ValidationFilter<ChangeJobApplicationStatusCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        applications.MapPost("{id:guid}/archive",
                async Task<Ok<JobApplicationResponse>> (Guid id, IJobApplicationService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await service.ArchiveAsync(id, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("ArchiveJobApplication")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        applications.MapPost("{id:guid}/restore",
                async Task<Ok<JobApplicationResponse>> (Guid id, IJobApplicationService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await service.RestoreAsync(id, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("RestoreJobApplication")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}