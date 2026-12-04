using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using RolePath.Api.Authentication;
using RolePath.Api.Filters;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.Companies.Responses;

namespace RolePath.Api.Endpoints;

public static class CompanyEndpoints
{
    private const string BaseRoute = "/api/v1/companies";

    public static IEndpointRouteBuilder MapCompanyEndpoints(this IEndpointRouteBuilder app)
    {
        var companies = app.MapGroup(BaseRoute)
            .RequireAuthorization()
            .WithTags("Companies");

        companies.MapGet("",
                async Task<Ok<IReadOnlyList<CompanyResponse>>> (string? search, ICompanyService companyService,
                    ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    if (search?.Length > 150)
                        TypedResults.ValidationProblem(new Dictionary<string, string[]>
                        {
                            ["search"] = ["Search cannot be longer than 150 characters"]
                        });

                    var response = await companyService.GetAllAsync(search, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("GetAllCompanies")
            .ProducesValidationProblem();

        companies.MapGet("{id:guid}", async Task<Ok<CompanyResponse>> (Guid id,
                ICompanyService companyService, ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                var response = await companyService.GetByIdAsync(id, user.GetUserId(), ct);

                if (response is null)
                    throw new CompanyNotFoundException();

                return TypedResults.Ok(response);
            })
            .WithName("GetCompanyById")
            .ProducesProblem(StatusCodes.Status404NotFound);

        companies.MapPost("/",
                async Task<CreatedAtRoute<CompanyResponse>> (CreateCompanyCommand command,
                    ICompanyService companyService, ClaimsPrincipal user, CancellationToken ct) =>
                {
                    var response = await companyService.CreateAsync(command, user.GetUserId(), ct);

                    return TypedResults.CreatedAtRoute(response, "GetCompanyById", new { id = response.Id });
                })
            .WithName("CreateCompany")
            .AddEndpointFilter<ValidationFilter<CreateCompanyCommand>>()
            .ProducesValidationProblem();

        companies.MapPut("{id:guid}",
                async Task<Ok<CompanyResponse>> (Guid id,
                    UpdateCompanyCommand command, ICompanyService companyService, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await companyService.UpdateAsync(id, command, user.GetUserId(), ct);

                    return TypedResults.Ok(response);
                })
            .WithName("UpdateCompany")
            .AddEndpointFilter<ValidationFilter<UpdateCompanyCommand>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        companies.MapDelete("{id:guid}",
                async Task<NoContent> (Guid id, ICompanyService companyService, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    await companyService.DeleteAsync(id, user.GetUserId(), ct);

                    return TypedResults.NoContent();
                }).WithName("DeleteCompany")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}