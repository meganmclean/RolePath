using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;
using NSubstitute;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Validation;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Validation;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.Component.Tests.Infrastructure;

public class ComponentTestContext : BunitContext
{
    public ICompanyApiClient CompanyApiClient { get; } = Substitute.For<ICompanyApiClient>();
    public IJobApplicationApiClient ApplicationApiClient { get; } = Substitute.For<IJobApplicationApiClient>();

    public ComponentTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton(CompanyApiClient);
        Services.AddSingleton(ApplicationApiClient);
        Services.AddSingleton<IApiCallRunner>(new ApiCallRunner(NullLoggerFactory.Instance));
        Services.AddSingleton<IValidator<CreateCompanyCommand>>(new CreateCompanyCommandValidator());
        Services.AddSingleton<IValidator<UpdateCompanyCommand>>(new UpdateCompanyCommandValidator());
        Services.AddSingleton<IValidator<CreateJobApplicationCommand>, CreateJobApplicationCommandValidator>();
        Services.AddSingleton<IValidator<UpdateJobApplicationCommand>, UpdateJobApplicationCommandValidator>();
    }
}