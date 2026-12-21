using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using RolePath.Api.Authentication;
using RolePath.Api.Filters;
using RolePath.Application.FollowUps;
using RolePath.Application.FollowUps.Commands;
using RolePath.Application.FollowUps.Responses;

namespace RolePath.Api.Endpoints;

public static class FollowUpEndpoints
{
    private const string BaseRoute = "/api/v1/applications/{applicationId:guid}/follow-ups";
    private const string OutstandingRoute = "/api/v1/follow-ups";

    private const string Tag = "Follow-ups";
    private const string GetByIdRouteName = "GetFollowUpById";

    public static IEndpointRouteBuilder MapFollowUpEndpoints(this IEndpointRouteBuilder app)
    {
        var followUps = app.MapGroup(BaseRoute)
            .RequireAuthorization()
            .WithTags(Tag);

        followUps.MapGet("",
                async Task<Ok<IReadOnlyList<FollowUpResponse>>> (Guid applicationId, IFollowUpService service,
                    ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await service.GetForApplicationAsync(applicationId, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("GetFollowUpsForApplication")
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapGet("/{id:guid}", async Task<Ok<FollowUpResponse>> (Guid applicationId, Guid id,
                IFollowUpService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.GetByIdAsync(applicationId, id, user.GetUserId(), ct);

                return TypedResults.Ok(response);
            })
            .WithName(GetByIdRouteName)
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapPost("", async Task<CreatedAtRoute<FollowUpResponse>> (Guid applicationId,
                CreateFollowUpCommand command, IFollowUpService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.CreateAsync(applicationId, command, user.GetUserId(), ct);

                return TypedResults.CreatedAtRoute(response, GetByIdRouteName, new { applicationId, id = response.Id });
            })
            .WithName("CreateFollowUp")
            .AddEndpointFilter<ValidationFilter<CreateFollowUpCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapPut("/{id:guid}", async Task<Ok<FollowUpResponse>> (Guid applicationId, Guid id,
                UpdateFollowUpCommand command, IFollowUpService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.UpdateAsync(applicationId, id, command, user.GetUserId(), ct);

                return TypedResults.Ok(response);
            })
            .WithName("UpdateFollowUp")
            .AddEndpointFilter<ValidationFilter<UpdateFollowUpCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapDelete("/{id:guid}",
                async Task<NoContent> (Guid applicationId, Guid id, IFollowUpService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    await service.DeleteAsync(applicationId, id, user.GetUserId(), ct);

                    return TypedResults.NoContent();
                })
            .WithName("DeleteFollowUp")
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapPost("/{id:guid}/complete", async Task<Ok<FollowUpResponse>> (Guid applicationId, Guid id,
                IFollowUpService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.CompleteAsync(applicationId, id, user.GetUserId(), ct);

                return TypedResults.Ok(response);
            })
            .WithName("CompleteFollowUp")
            .ProducesProblem(StatusCodes.Status404NotFound);

        followUps.MapPost("/{id:guid}/reopen", async Task<Ok<FollowUpResponse>> (Guid applicationId, Guid id,
                IFollowUpService service, ClaimsPrincipal user, CancellationToken ct) =>
            {
                var response = await service.ReopenAsync(applicationId, id, user.GetUserId(), ct);

                return TypedResults.Ok(response);
            })
            .WithName("ReopenFollowUp")
            .ProducesProblem(StatusCodes.Status404NotFound);

        var outstandingFollowUps = app.MapGroup(OutstandingRoute)
            .RequireAuthorization()
            .WithTags(Tag);

        outstandingFollowUps.MapGet("/outstanding",
                async Task<Ok<OutstandingFollowUpsResponse>> (IFollowUpService service, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await service.GetOutstandingAsync(user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("GetOutstandingFollowUps");

        return app;
    }
}