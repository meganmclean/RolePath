using FluentValidation;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Validation;
using RolePath.Web.ApiClients.Companies;

namespace RolePath.Component.Tests.TestInfrastructure;

public class CompanyDialogTestContext : BunitContext
{
    public ICompanyApiClient ApiClient { get; } = Substitute.For<ICompanyApiClient>();

    public CompanyDialogTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton(ApiClient);
        Services.AddSingleton<IValidator<CreateCompanyCommand>>(new CreateCompanyCommandValidator());
        Services.AddSingleton<IValidator<UpdateCompanyCommand>>(new UpdateCompanyCommandValidator());
    }
}