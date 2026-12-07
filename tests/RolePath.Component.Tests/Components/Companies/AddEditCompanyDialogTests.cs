using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RolePath.Application.Common;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Responses;
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestData;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Companies;

namespace RolePath.Component.Tests.Components.Companies;

public class AddEditCompanyDialogTests
{
    [Fact]
    public async Task WhenCreatingCompany_DisplaysEmptyForm()
    {
        await using var context = new ComponentTestContext();

        var provider = context.RenderDialogProvider();

        await provider.OpenDialogAsync<AddEditCompanyDialog>("Add company");

        provider.WaitForAssertion(() =>
        {
            var fields = provider.FindComponents<MudTextField<string>>();

            fields.Should().HaveCount(4);
            fields.Should().OnlyContain(field => string.IsNullOrEmpty(field.Instance.Value));

            provider.Markup.Should().Contain("Add company");
            provider.Markup.Should().Contain("Cancel");
        });
    }

    [Fact]
    public async Task WhenEditingCompany_PopulatesExistingValues()
    {
        await using var context = new ComponentTestContext();

        var company = CompanyResponses.Create();

        var parameters = new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company }, };

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider, company);
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-dialog-title").TextContent.Should().Contain("Edit Company");

            provider.Find(".mud-dialog-actions").TextContent
                .Should().Contain("Save changes");

            var fields = provider.FindComponents<MudTextField<string>>();

            fields.Should().HaveCount(4);

            fields[0].Instance.GetState(x => x.Value).Should().Be(company.Name);
            fields[1].Instance.GetState(x => x.Value).Should().Be(company.WebsiteUrl);
            fields[2].Instance.GetState(x => x.Value).Should().Be(company.Location);
            fields[3].Instance.GetState(x => x.Value).Should().Be(company.Notes);
        });
    }

    [Fact]
    public async Task WhenClientValidationFails_DisplaysFieldErrorsAndPreventsSubmission()
    {
        await using var context = new ComponentTestContext();
        
        var provider = context.Render<MudDialogProvider>();

        await OpenDialogAsync(provider);

        var addButton = provider.DialogButton("Add company");

        await addButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            var nameField = provider.FindComponents<MudTextField<string>>()
                .Single(f => f.Instance.Label == "Company name");
            nameField.Instance.ValidationErrors.Should().Contain("Company name must be between 2 and 150 characters.");
        });

        _ = context.CompanyApiClient.DidNotReceiveWithAnyArgs().CreateAsync(default!);

        provider.Find(".mud-dialog-content").Should().NotBeNull();
    }

    [Fact]
    public async Task WhenCreateSucceeds_ClosesDialogWithSuccess()
    {
        await using var context = new ComponentTestContext();
        
        var expected = CompanyResponses.Create();

        context.CompanyApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>()).Returns(expected);

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider);

        await provider.SetTextFieldAsync("Company name", expected.Name);
        await provider.SetTextFieldAsync("Website URL", expected.WebsiteUrl);
        await provider.SetTextFieldAsync("Location", expected.Location);
        await provider.SetTextFieldAsync("Notes", expected.Notes);

        var addButton = provider.DialogButton("Add company");

        await addButton.ClickAsync();

        await context.CompanyApiClient.Received(1).CreateAsync(
            Arg.Is<CreateCompanyCommand>(c =>
                c.Name == expected.Name &&
                c.WebsiteUrl == expected.WebsiteUrl &&
                c.Location == expected.Location &&
                c.Notes == expected.Notes)
        );

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeFalse();
        result.Data.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task WhenUpdateSucceeds_ClosesDialogWithSuccess()
    {
        await using var context = new ComponentTestContext();
        
        var companyId = Guid.NewGuid();

        var company = CompanyResponses.Create() with { Id = companyId };
        var updatedCompany = company with { Name = "Lego Australia", Location = "Perth" };

        context.CompanyApiClient.UpdateAsync(companyId, Arg.Any<UpdateCompanyCommand>())
            .Returns(updatedCompany);

        var parameters = new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company } };

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider, company);
        
        await provider.SetTextFieldAsync("Company name", updatedCompany.Name);
        await provider.SetTextFieldAsync("Location", updatedCompany.Location);

        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();

        await context.CompanyApiClient.Received(1).UpdateAsync(companyId,
            Arg.Is<UpdateCompanyCommand>(c => c.Name == updatedCompany.Name &&
                                              c.WebsiteUrl == updatedCompany.WebsiteUrl &&
                                              c.Location == updatedCompany.Location &&
                                              c.Notes == updatedCompany.Notes));

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeFalse();
        result.Data.Should().BeEquivalentTo(updatedCompany);
    }

    [Fact]
    public async Task WhenApiReturnsValidationErrors_DisplaysFieldErrors()
    {
        await using var context = new ComponentTestContext();
        
        const string serverError = "The server rejected this website URL.";

        var errors = new Dictionary<string, string[]> { ["WebsiteUrl"] = [serverError] };

        var company = CompanyResponses.Create();

        var apiException = new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
            errors: errors);

        context.CompanyApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>())
            .ThrowsAsync(apiException);

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider);

        await provider.SetTextFieldAsync("Company name", company.Name);
        await provider.SetTextFieldAsync("Website URL", company.WebsiteUrl);
        await provider.SetTextFieldAsync("Location", company.Location);
        await provider.SetTextFieldAsync("Notes", company.Notes);

        var addButton = provider.DialogButton("Add company");

        await addButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            var websiteField = provider.FindComponents<MudTextField<string>>()
                .Single(field => field.Instance.Label == "Website URL");

            websiteField.Instance.ValidationErrors.Should().Contain(serverError);
            websiteField.Instance.GetState(x => x.Value).Should().Be("https://lego.com");
        });

        await context.CompanyApiClient.Received(1).CreateAsync(Arg.Any<CreateCompanyCommand>());

        provider.Find(".mud-dialog-content").Should().NotBeNull();
    }

    [Fact]
    public async Task WhenApiReturnsConflict_DisplaysErrorMessage()
    {
        await using var context = new ComponentTestContext();
        
        var company = CompanyResponses.Create("Nike");

        var apiException = new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.DuplicateCompanyName, null, null);

        context.CompanyApiClient.UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>()).ThrowsAsync(apiException);

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider, company);

        await provider.SetTextFieldAsync("Company name", "Lego");

        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent
                .Should().Contain(ApiErrorMessages.ForCode(ApiErrorCodes.DuplicateCompanyName));

            var updatedNameField = provider.FindComponents<MudTextField<string>>()
                .Single(f => f.Instance.Label == "Company name");

            updatedNameField.Instance.GetState(x => x.Value).Should().Be("Lego");

            provider.Find(".mud-dialog-content").Should().NotBeNull();
        });

        await context.CompanyApiClient.Received(1)
            .UpdateAsync(
                company.Id,
                Arg.Is<UpdateCompanyCommand>(c => c.Name == "Lego"));
    }

    [Fact]
    public async Task WhenApiFails_PreservesFormValues()
    {
        await using var context = new ComponentTestContext();
        
        var company = CompanyResponses.Create();

        context.CompanyApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var provider = context.RenderDialogProvider();

        await OpenDialogAsync(provider);

        var fields = provider.FindComponents<MudTextField<string>>();

        await provider.InvokeAsync(() =>
            fields.Single(f => f.Instance.Label == "Company name").Instance.ValueChanged
                .InvokeAsync(company.Name));

        await provider.InvokeAsync(() =>
            fields.Single(f => f.Instance.Label == "Website URL").Instance.ValueChanged
                .InvokeAsync(company.WebsiteUrl));

        await provider.InvokeAsync(() =>
            fields.Single(f => f.Instance.Label == "Location").Instance.ValueChanged
                .InvokeAsync(company.Location));

        await provider.InvokeAsync(() =>
            fields.Single(f => f.Instance.Label == "Notes").Instance.ValueChanged
                .InvokeAsync(company.Notes));

        var addButton = provider.DialogButton("Add company");

        await addButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should()
                .Contain(ApiErrorMessages.ConnectionFailed);

            var currentFields = provider.FindComponents<MudTextField<string>>();

            currentFields.Single(f => f.Instance.Label == "Company name").Instance
                .GetState(x => x.Value).Should().Be(company.Name);

            currentFields.Single(f => f.Instance.Label == "Website URL").Instance
                .GetState(x => x.Value).Should().Be(company.WebsiteUrl);

            currentFields.Single(f => f.Instance.Label == "Location").Instance
                .GetState(x => x.Value).Should().Be(company.Location);

            currentFields.Single(f => f.Instance.Label == "Notes").Instance
                .GetState(x => x.Value).Should().Be(company.Notes);

            provider.Find(".mud-dialog-content").Should().NotBeNull();
        });

        await context.CompanyApiClient.Received(1).CreateAsync(Arg.Any<CreateCompanyCommand>());
    }

    [Fact]
    public async Task WhenCancelled_ClosesWithoutSaving()
    {
        await using var context = new ComponentTestContext();

        var provider = context.RenderDialogProvider();

        var dialogReference = await OpenDialogAsync(provider);

        var cancelButton = provider.DialogButton("Cancel");

        await cancelButton.ClickAsync();

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeTrue();

        await context.CompanyApiClient.DidNotReceiveWithAnyArgs().CreateAsync(default!);

        await context.CompanyApiClient.DidNotReceiveWithAnyArgs().UpdateAsync(default, default!);
    }

    [Fact]
    public async Task WhenFieldErrorExists_FieldAndBannerErrorMessagesAreShown()
    {
        await using var context = new ComponentTestContext();
        
        var company = CompanyResponses.Create();

        context.CompanyApiClient
            .UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
                new Dictionary<string, string[]>
                {
                    ["Name"] = ["Company name must be between 2 and 150 characters."],
                }));

        var provider = context.RenderDialogProvider();

        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company },
        };
        
        await OpenDialogAsync(provider, company);
        
        provider.WaitForElement(".mud-dialog");
        
        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ValidationFailed);

            provider.Find(".mud-input-error").TextContent.Should()
                .Contain("Company name must be between 2 and 150 characters.");
        });
    }

    [Fact]
    public async Task WhenErrorForPropertyWithNoFieldExists_BannerErrorMessageIsShown()
    {
        await using var context = new ComponentTestContext();
        
        var company = CompanyResponses.Create();

        context.CompanyApiClient
            .UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
                new Dictionary<string, string[]>
                {
                    ["Version"] = ["Version is required"]
                }));

        var provider = context.RenderDialogProvider();

        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company },
        };
        
        await OpenDialogAsync(provider, company);
        
        provider.WaitForElement(".mud-dialog");
        
        var saveButton = provider.DialogButton("Save changes");

        await saveButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ValidationFailed);
            provider.Find(".mud-alert").TextContent.Should().Contain("Version is required");
        });
    }
    
    private static Task<IDialogReference> OpenDialogAsync(
        IRenderedComponent<MudDialogProvider> provider, Application.Companies.Responses.CompanyResponse? company = null)
        => company is null
            ? provider.OpenDialogAsync<AddEditCompanyDialog>("Add Company")
            : provider.OpenDialogAsync("Edit Company",
                new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company } });
}