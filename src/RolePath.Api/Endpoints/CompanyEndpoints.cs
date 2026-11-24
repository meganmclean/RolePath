using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using RolePath.Api.Authentication;
using RolePath.Api.Filters;
using RolePath.Application.Companies;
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
            async Task<Ok<IReadOnlyList<CompanyResponse>>> (ICompanyService companyService, ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                var response = await companyService.GetAllAsync(user.GetUserId(), ct);

                return TypedResults.Ok(response);
            }).WithName("GetAllCompanies");

        companies.MapGet("{id:guid}", async Task<Results<Ok<CompanyResponse>, NotFound>> (Guid id,
            ICompanyService companyService, ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var response = await companyService.GetByIdAsync(id, user.GetUserId(), ct);

            if (response is null)
                return TypedResults.NotFound();

            return TypedResults.Ok(response);
        }).WithName("GetCompanyById");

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
                async Task<Results<Ok<CompanyResponse>, NotFound>> (Guid id,
                    UpdateCompanyCommand command, ICompanyService companyService, ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var response = await companyService.UpdateAsync(id, command, user.GetUserId(), ct);

                    if (response is null)
                        return TypedResults.NotFound();

                    return TypedResults.Ok(response);
                })
            .WithName("UpdateCompany")
            .AddEndpointFilter<ValidationFilter<UpdateCompanyCommand>>()
            .ProducesValidationProblem();

        companies.MapDelete("{id:guid}",
            async Task<Results<NoContent, NotFound>> (Guid id, ICompanyService companyService, ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                var response = await companyService.DeleteAsync(id, user.GetUserId(), ct);
                if (!response)
                    return TypedResults.NotFound();
                return TypedResults.NoContent();
            }).WithName("DeleteCompany");

        return app;
    }
}