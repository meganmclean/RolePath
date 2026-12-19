using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using RolePath.Api.Authentication;
using RolePath.Api.Filters;
using RolePath.Application.Interviews;
using RolePath.Application.Interviews.Commands;
using RolePath.Application.Interviews.Responses;

namespace RolePath.Api.Endpoints;

public static class InterviewEndpoints
{
    private const string BaseRoute = "/api/v1/applications/{applicationId:guid}/interviews";
    private const string GetByIdRouteName = "GetInterviewById";

    public static IEndpointRouteBuilder MapInterviewEndpoints(this IEndpointRouteBuilder app)
    {
        var interviews = app.MapGroup(BaseRoute)
            .RequireAuthorization()
            .WithTags("Interviews");

        interviews.MapGet("",
                async Task<Ok<IReadOnlyList<InterviewResponse>>> (Guid applicationId, IInterviewService service,
                    ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.GetForApplicationAsync(applicationId, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("GetInterviewsForApplication")
            .ProducesProblem(StatusCodes.Status404NotFound);

        interviews.MapGet("/{id:guid}",
                async Task<Ok<InterviewResponse>> (Guid applicationId, Guid id, IInterviewService service,
                    ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.GetByIdAsync(applicationId, id, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName(GetByIdRouteName)
            .ProducesProblem(StatusCodes.Status404NotFound);

        interviews.MapPost("",
                async Task<CreatedAtRoute<InterviewResponse>> (Guid applicationId, CreateInterviewCommand command,
                    IInterviewService service, ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.CreateAsync(applicationId, command, user.GetUserId(), ct);

                    return TypedResults.CreatedAtRoute(response, GetByIdRouteName, new { applicationId, id = response.Id });
                })
            .WithName("CreateInterview")
            .AddEndpointFilter<ValidationFilter<CreateInterviewCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        interviews.MapPut("/{id:guid}",
                async Task<Ok<InterviewResponse>> (Guid applicationId, Guid id, UpdateInterviewCommand command,
                    IInterviewService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await service.UpdateAsync(applicationId, id, command, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("UpdateInterview")
            .AddEndpointFilter<ValidationFilter<UpdateInterviewCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        interviews.MapDelete("/{id:guid}",
                async Task<NoContent> (Guid applicationId, Guid id, IInterviewService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    await service.DeleteAsync(applicationId, id, user.GetUserId(), ct);

                    return TypedResults.NoContent();
                })
            .WithName("DeleteInterview")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}