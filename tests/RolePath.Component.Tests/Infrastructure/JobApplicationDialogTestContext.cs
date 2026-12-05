using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;
using NSubstitute;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Validation;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.Component.Tests.Infrastructure;

public class JobApplicationDialogTestContext : BunitContext
{
    public IJobApplicationApiClient ApplicationApiClient { get; } = Substitute.For<IJobApplicationApiClient>();
    public ICompanyApiClient CompanyApiClient { get; } = Substitute.For<ICompanyApiClient>();

    public JobApplicationDialogTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<IApiCallRunner>(new ApiCallRunner(NullLoggerFactory.Instance));
        Services.AddSingleton(ApplicationApiClient);
        Services.AddSingleton(CompanyApiClient);
        Services.AddSingleton<IValidator<CreateJobApplicationCommand>>(new CreateJobApplicationCommandValidator());
        Services.AddSingleton<IValidator<UpdateJobApplicationCommand>>(new UpdateJobApplicationCommandValidator());
    }
    
}