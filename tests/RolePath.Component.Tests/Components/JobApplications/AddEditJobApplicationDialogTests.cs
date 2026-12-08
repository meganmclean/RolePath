using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;
using RolePath.Application.JobApplications.Commands;
using RolePath.Application.JobApplications.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Domain.Enums;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.JobApplications;

namespace RolePath.Component.Tests.Components.JobApplications;

public class AddEditJobApplicationDialogTests
{
    [Fact]
    public async Task Open_InCreateMode_ShowsEmptyForm()
    {
        await using var context = new ComponentTestContext();

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider);

        provider.Field<MudAutocomplete<Guid?>, Guid?>("Company").Instance.GetState(x => x.Value).Should().Be(null);
        provider.TextField("Job title").Instance.GetState(x => x.Value).Should().Be(string.Empty);
        provider.Field<MudSelect<WorkArrangement>, WorkArrangement>("Work arrangement").Instance.GetState(x => x.Value)
            .Should().Be(WorkArrangement.Unspecified);
        provider.Field<MudSelect<EmploymentType>, EmploymentType>("Employment type").Instance.GetState(x => x.Value)
            .Should().Be(EmploymentType.Unspecified);
        provider.DialogButton("Add application").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Open_InEditMode_PopulatesFields()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);

        var application = JobApplicationResponses.Create() with
        {
            CompanyId = company.Id,
            CompanyName = company.Name
        };

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider, application);

        provider.Field<MudAutocomplete<Guid?>, Guid?>("Company").Instance.GetState(x => x.Value).Should()
            .Be(application.CompanyId);
        provider.TextField("Job title").Instance.GetState(x => x.Value).Should().Be(application.JobTitle);
        provider.Field<MudSelect<WorkArrangement>, WorkArrangement>("Work arrangement").Instance.GetState(x => x.Value)
            .Should().Be(application.WorkArrangement);
        provider.Field<MudSelect<EmploymentType>, EmploymentType>("Employment type").Instance.GetState(x => x.Value)
            .Should().Be(application.EmploymentType);
        provider.DialogButton("Save changes").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Save_InCreateMode_WhenValid_CreatesAndClosesWithOk()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);

        var created = JobApplicationResponses.Create() with
        {
            CompanyId = company.Id,
            CompanyName = company.Name,
            JobTitle = "Platform Engineer"
        };

        context.JobApplicationApiClient
            .CreateAsync(Arg.Any<CreateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .Returns(created);

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider);

        await provider.SetFieldAsync<MudAutocomplete<Guid?>, Guid?>("Company", company.Id);
        await provider.SetTextFieldAsync("Job title", "Platform Engineer");

        await provider.DialogButton("Add application").ClickAsync();

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeFalse();
        result.Data.Should().Be(created);

        await context.JobApplicationApiClient.Received(1).CreateAsync(
            Arg.Is<CreateJobApplicationCommand>(c => c.CompanyId == company.Id && c.JobTitle == "Platform Engineer"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_InEditMode_WhenValid_UpdatesAndClosesWithOk()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);

        var application = JobApplicationResponses.Create() with { CompanyId = company.Id, CompanyName = company.Name };
        var updated = application with { JobTitle = "Fullstack Developer", Version = Guid.NewGuid() };

        context.JobApplicationApiClient
            .UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .Returns(updated);

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider, application);

        await provider.SetTextFieldAsync("Job title", "Fullstack Developer");
        await provider.DialogButton("Save changes").ClickAsync();

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeFalse();
        result.Data.Should().Be(updated);

        await context.JobApplicationApiClient.Received(1).UpdateAsync(
            Arg.Is(application.Id),
            Arg.Is<UpdateJobApplicationCommand>(c =>
                c.CompanyId == company.Id && c.JobTitle == "Fullstack Developer" && c.Version == application.Version),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_WhenJobTitleMissing_DoesNotCallApi()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider);

        await provider.SetFieldAsync<MudAutocomplete<Guid?>, Guid?>("Company", company.Id);

        await provider.DialogButton("Add application").ClickAsync();

        provider.WaitForAssertion(() =>
            provider.TextField("Job title").Instance.ValidationErrors.Should().NotBeEmpty());

        await context.JobApplicationApiClient.Received(0)
            .CreateAsync(Arg.Any<CreateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_WhenApiReturnsFieldError_ShowsItOnFieldAndKeepsInput()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);
        var application = JobApplicationResponses.Create() with { CompanyId = company.Id, CompanyName = company.Name };

        const string jobTitle = "Senior Developer";
        const string serverError = "This job title is not allowed.";

        // The title is valid on the client; the error stands in for a rule only the server knows.
        // TODO(M3): switch to AppliedOn (the real server-only rule) once the date picker exists.
        context.JobApplicationApiClient
            .UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                HttpStatusCode.BadRequest,
                ApiErrorCodes.ValidationFailed,
                null,
                null,
                new Dictionary<string, string[]> { ["JobTitle"] = [serverError] }));

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider, application);

        await provider.SetTextFieldAsync("Job title", jobTitle);

        await provider.DialogButton("Save changes").ClickAsync();

        provider.WaitForAssertion(() =>
        {
            var field = provider.TextField("Job title");

            field.Instance.ValidationErrors.Should().Contain(serverError);
            field.Instance.GetState(x => x.Value).Should().Be(jobTitle);

            dialogReference.Result.IsCompleted.Should().BeFalse();
        });

        await context.JobApplicationApiClient.Received(1).UpdateAsync(
            application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_WithoutChanges_Closes()
    {
        await using var context = new ComponentTestContext();

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider);

        await provider.DialogButton("Cancel").ClickAsync();

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeTrue();
    }

    [Fact]
    public async Task Cancel_WithUnsavedChanges_AsksToDiscard()
    {
        await using var context = new ComponentTestContext();

        var company = StubCompanies(context);
        var application = JobApplicationResponses.Create() with { CompanyId = company.Id, CompanyName = company.Name };

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider, application);

        await provider.SetTextFieldAsync("Job title", "Senior Developer");

        // Not awaited yet: the cancel handler waits for the user's answer to the message box.
        var cancelClick = provider.DialogButton("Cancel").ClickAsync();

        provider.WaitForAssertion(() =>
            provider.Markup.Should().Contain("Discard unsaved changes?"));

        await provider.DialogButton("Keep editing").ClickAsync();
        await cancelClick;

        provider.WaitForAssertion(() =>
        {
            provider.Markup.Should().NotContain("Discard unsaved changes?");
            provider.TextField("Job title").Instance.GetState(x => x.Value).Should().Be("Senior Developer");
            dialogReference.Result.IsCompleted.Should().BeFalse();
        });
    }

    [Fact]
    public async Task Save_WhenConcurrencyConflict_ShowsCatalogMessage()
    {
        await using var context = new ComponentTestContext();

        var company = CompanyResponses.Create();
        var application = JobApplicationResponses.Create() with { CompanyId = company.Id };

        context.CompanyApiClient.GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>())
            .Returns([company]);

        context.JobApplicationApiClient
            .UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.ConcurrencyConflict, null, null));

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider, application);

        await provider.SetTextFieldAsync("Job title", "Senior Developer");

        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain(ApiErrorMessages.ForCode(ApiErrorCodes.ConcurrencyConflict));

            dialogReference.Result.IsCompleted.Should().BeFalse();
        });

        await context.JobApplicationApiClient.Received(1).UpdateAsync(application.Id,
            Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_WhenSelectedCompanyNoLongerExists_ShowsContextualMessage()
    {
        await using var context = new ComponentTestContext();

        var application = JobApplicationResponses.Create();

        context.JobApplicationApiClient
            .UpdateAsync(application.Id, Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.NotFound, ApiErrorCodes.CompanyNotFound,
                ApiErrorCodes.CompanyNotFound, null));

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider, application);

        await provider.SetTextFieldAsync("Job title", "Senior Developer");

        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain("The selected company no longer exists. Choose another company and try again.");
        });

        await context.JobApplicationApiClient.Received(1).UpdateAsync(application.Id,
            Arg.Any<UpdateJobApplicationCommand>(), Arg.Any<CancellationToken>());
    }

    private static Task<IDialogReference> OpenDialogAsync(
        IRenderedComponent<MudDialogProvider> provider, JobApplicationResponse? application = null)
        => application is null
            ? provider.OpenDialogAsync<AddEditJobApplicationDialog>("Add Job Application")
            : provider.OpenDialogAsync("Edit Job Application",
                new DialogParameters<AddEditJobApplicationDialog> { { x => x.Application, application } });

    private static CompanyResponse StubCompanies(ComponentTestContext context)
    {
        var company = CompanyResponses.Create();

        context.CompanyApiClient
            .GetAllAsync(Arg.Any<CompanyQuery>(), Arg.Any<CancellationToken>())
            .Returns([company]);

        return company;
    }
}