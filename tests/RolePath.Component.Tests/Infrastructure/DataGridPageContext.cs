using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Validation;
using RolePath.Web.ApiClients;

namespace RolePath.Component.Tests.Infrastructure;

public static class DataGridPageContext
{
    public static BunitContext Create()
    {
        var context = new BunitContext();

        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddMudServices();
        context.AddAuthorization().SetAuthorized("Test User");
        context.Services.AddSingleton<IApiCallRunner>(new ApiCallRunner(NullLoggerFactory.Instance));
        context.Services.AddSingleton<IValidator<CreateCompanyCommand>, CreateCompanyCommandValidator>();
        context.Services.AddSingleton<IValidator<UpdateCompanyCommand>, UpdateCompanyCommandValidator>();
        
        return context;
    }
}