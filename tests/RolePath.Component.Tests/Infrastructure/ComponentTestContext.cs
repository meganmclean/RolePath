using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using RolePath.Application.Common.Pagination;
using RolePath.Application.Common.Time;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Validation;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Queries;
using RolePath.Application.JobApplications.Responses;
using RolePath.Application.JobApplications.Validation;
using RolePath.Tests.Shared.Infrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.ApiClients.Companies;
using RolePath.Web.ApiClients.FollowUps;
using RolePath.Web.ApiClients.Interviews;
using RolePath.Web.ApiClients.JobApplications;

namespace RolePath.Component.Tests.Infrastructure;

internal sealed class ComponentTestContext : BunitContext
{
    public ICompanyApiClient CompanyApiClient { get; } = Substitute.For<ICompanyApiClient>();
    public IJobApplicationApiClient JobApplicationApiClient { get; } = Substitute.For<IJobApplicationApiClient>();

    public IInterviewApiClient InterviewApiClient { get; } = Substitute.For<IInterviewApiClient>();

    public IFollowUpApiClient FollowUpApiClient { get; } = Substitute.For<IFollowUpApiClient>();

    public IRenderedComponent<MudDialogProvider> RenderDialogProvider() => Render<MudDialogProvider>();

    public FixedUserClock Clock { get; } = new(new DateOnly(2026, 12, 9));

    public ComponentTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        Services.AddMudServices();

        Services.AddSingleton(CompanyApiClient);
        Services.AddSingleton(JobApplicationApiClient);
        Services.AddSingleton(InterviewApiClient);
        Services.AddSingleton(FollowUpApiClient);

        // The application details page renders three sections that load their own data
        // (status history, interviews, follow-ups). Page tests render them too, so give
        // their list calls an explicit empty default rather than relying on NSubstitute's
        // auto-values. Only child-section calls belong here: a component's own data must
        // be set up in each test. A test's more specific Returns(...) overrides these.
        JobApplicationApiClient.GetStatusHistoryAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns([]);
        FollowUpApiClient.GetForApplicationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns([]);
        InterviewApiClient.GetForApplicationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns([]);

        Services.AddSingleton<IApiCallRunner>(new ApiCallRunner(NullLoggerFactory.Instance));

        Services.AddSingleton<IUserClock>(Clock);

        Services.AddSingleton<IValidator<CreateCompanyCommand>, CreateCompanyCommandValidator>();
        Services.AddSingleton<IValidator<UpdateCompanyCommand>, UpdateCompanyCommandValidator>();
        Services.AddSingleton<IValidator<CreateJobApplicationCommand>, CreateJobApplicationCommandValidator>();
        Services.AddSingleton<IValidator<UpdateJobApplicationCommand>, UpdateJobApplicationCommandValidator>();
    }

    public IDialogService StubDialogResult<TDialog>(DialogResult result) where TDialog : IComponent
    {
        var reference = Substitute.For<IDialogReference>();
        reference.Result.Returns(Task.FromResult<DialogResult?>(result));

        var dialogService = Substitute.For<IDialogService>();

        dialogService.ShowAsync<TDialog>(Arg.Any<string?>())
            .Returns(Task.FromResult(reference));

        dialogService.ShowAsync<TDialog>(Arg.Any<string?>(), Arg.Any<DialogParameters>())
            .Returns(Task.FromResult(reference));

        Services.AddSingleton(dialogService);

        return dialogService;
    }
}