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
using RolePath.Component.Tests.Infrastructure;
using RolePath.Component.Tests.TestInfrastructure;
using RolePath.Web.ApiClients;
using RolePath.Web.Components.Companies;

namespace RolePath.Component.Tests.Components.Companies;

public class AddEditCompanyDialogTests
{
    [Fact]
    public async Task WhenCreatingCompany_DisplaysEmptyForm()
    {
        await using var context = new CompanyDialogTestContext();

        var provider = context.Render<MudDialogProvider>();

        var dialogService = context.Services.GetRequiredService<IDialogService>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Add Company"));

        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-dialog-title").TextContent
                .Should().Contain("Add Company");

            var fields = provider.FindComponents<MudTextField<string>>();

            fields.Should().HaveCount(4);
            fields.Should().OnlyContain(field => string.IsNullOrEmpty(field.Instance.Value));

            provider.Markup.Should().Contain("Add Company");
            provider.Markup.Should().Contain("Cancel");
        });
    }

    [Fact]
    public async Task WhenEditingCompany_PopulatesExistingValues()
    {
        await using var context = new CompanyDialogTestContext();

        var company = CompanyTestData.CreateResponse();

        var parameters = new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company }, };

        var provider = context.Render<MudDialogProvider>();

        var dialogService = context.Services.GetRequiredService<IDialogService>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters));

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
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var provider = context.Render<MudDialogProvider>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Add Company"));

        var addButton = provider.FindAll("button")
            .Single(b => b.TextContent.Trim() == "Add Company");

        await addButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            var nameField = provider.FindComponents<MudTextField<string>>()
                .Single(f => f.Instance.Label == "Company name");
            nameField.Instance.ValidationErrors.Should().Contain("Company name must be between 2 and 150 characters.");
        });

        _ = context.ApiClient.DidNotReceiveWithAnyArgs().CreateAsync(default!);

        provider.Find(".mud-dialog-content").Should().NotBeNull();
    }

    [Fact]
    public async Task WhenCreateSucceeds_ClosesDialogWithSuccess()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var expected = CompanyTestData.CreateResponse();

        context.ApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>()).Returns(expected);

        var provider = context.Render<MudDialogProvider>();

        var dialogReference = await provider.InvokeAsync(() =>
            dialogService.ShowAsync<AddEditCompanyDialog>("Add Company"));

        await SetFieldAsync(provider, "Company name", expected.Name);
        await SetFieldAsync(provider, "Website URL", expected.WebsiteUrl);
        await SetFieldAsync(provider, "Location", expected.Location);
        await SetFieldAsync(provider, "Notes", expected.Notes);

        var addButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Add Company");

        await addButton.ClickAsync();

        await context.ApiClient.Received(1).CreateAsync(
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
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var companyId = Guid.NewGuid();

        var company = CompanyTestData.CreateResponse() with { Id = companyId };
        var updatedCompany = company with { Name = "Lego Australia", Location = "Perth" };

        context.ApiClient.UpdateAsync(companyId, Arg.Any<UpdateCompanyCommand>())
            .Returns(updatedCompany);

        var parameters = new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company } };

        var provider = context.Render<MudDialogProvider>();

        var dialogReference = await provider.InvokeAsync(() =>
            dialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters));

        await SetFieldAsync(provider, "Company name", updatedCompany.Name);
        await SetFieldAsync(provider, "Location", updatedCompany.Location);

        var saveButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");

        await saveButton.ClickAsync();

        await context.ApiClient.Received(1).UpdateAsync(companyId,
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
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        const string serverError = "The server rejected this website URL.";

        var errors = new Dictionary<string, string[]> { ["WebsiteUrl"] = [serverError] };

        var company = CompanyTestData.CreateResponse();

        var apiException = new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
            errors: errors);

        context.ApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>())
            .ThrowsAsync(apiException);

        var provider = context.Render<MudDialogProvider>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Add Company"));

        await SetFieldAsync(provider, "Company name", company.Name);
        await SetFieldAsync(provider, "Website URL", company.WebsiteUrl);
        await SetFieldAsync(provider, "Location", company.Location);
        await SetFieldAsync(provider, "Notes", company.Notes);

        var addButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Add Company");

        await addButton.ClickAsync();

        provider.WaitForAssertion(() =>
        {
            var websiteField = provider.FindComponents<MudTextField<string>>()
                .Single(field => field.Instance.Label == "Website URL");

            websiteField.Instance.ValidationErrors.Should().Contain(serverError);
            websiteField.Instance.GetState(x => x.Value).Should().Be("https://lego.com");
        });

        context.ApiClient.Received(1).CreateAsync(Arg.Any<CreateCompanyCommand>());

        provider.Find(".mud-dialog-content").Should().NotBeNull();
    }

    [Fact]
    public async Task WhenApiReturnsConflict_DisplaysErrorMessage()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse("Nike");

        var apiException = new ApiException(HttpStatusCode.Conflict, ApiErrorCodes.DuplicateCompanyName, null, null);

        context.ApiClient.UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>()).ThrowsAsync(apiException);

        var parameters = new DialogParameters<AddEditCompanyDialog> { { x => x.Company, company } };

        var provider = context.Render<MudDialogProvider>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters));

        await SetFieldAsync(provider, "Company name", "Lego");

        var saveButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");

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

        await context.ApiClient.Received(1)
            .UpdateAsync(
                company.Id,
                Arg.Is<UpdateCompanyCommand>(c => c.Name == "Lego"));
    }

    [Fact]
    public async Task WhenApiFails_PreservesFormValues()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();

        context.ApiClient.CreateAsync(Arg.Any<CreateCompanyCommand>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var provider = context.Render<MudDialogProvider>();

        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Add Company"));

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

        var addButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Add Company");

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

        await context.ApiClient.Received(1).CreateAsync(Arg.Any<CreateCompanyCommand>());
    }

    [Fact]
    public async Task WhenCancelled_ClosesWithoutSaving()
    {
        await using var context = new CompanyDialogTestContext();

        var provider = context.Render<MudDialogProvider>();

        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var dialogReference = await provider.InvokeAsync(() => dialogService
            .ShowAsync<AddEditCompanyDialog>("Add company"));

        var cancelButton = provider.FindAll(".mud-dialog-actions button")
            .Single(button => button.TextContent.Trim() == "Cancel");

        await cancelButton.ClickAsync();

        var result = await dialogReference.Result;

        result.Should().NotBeNull();
        result.Canceled.Should().BeTrue();

        await context.ApiClient.DidNotReceiveWithAnyArgs().CreateAsync(default!);

        await context.ApiClient.DidNotReceiveWithAnyArgs().UpdateAsync(default, default!);
    }

    [Fact]
    public async Task WhenFieldErrorExists_FieldAndBannerErrorMessagesAreShown()
    {
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();

        context.ApiClient
            .UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
                new Dictionary<string, string[]>
                {
                    ["Name"] = ["Company name must be between 2 and 150 characters."],
                }));

        var provider =  context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company },
        };
        
        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters));
        
        provider.WaitForElement(".mud-dialog");
        
        var saveButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");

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
        await using var context = new CompanyDialogTestContext();
        var dialogService = context.Services.GetRequiredService<IDialogService>();

        var company = CompanyTestData.CreateResponse();

        context.ApiClient
            .UpdateAsync(company.Id, Arg.Any<UpdateCompanyCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.BadRequest, ApiErrorCodes.ValidationFailed, null, null,
                new Dictionary<string, string[]>
                {
                    ["Version"] = ["Version is required"]
                }));

        var provider =  context.Render<MudDialogProvider>();

        var parameters = new DialogParameters<AddEditCompanyDialog>
        {
            { x => x.Company, company },
        };
        
        await provider.InvokeAsync(() => dialogService.ShowAsync<AddEditCompanyDialog>("Edit Company", parameters));
        
        provider.WaitForElement(".mud-dialog");
        
        var saveButton = provider.FindAll(".mud-dialog-actions button")
            .Single(b => b.TextContent.Trim() == "Save changes");

        await saveButton.ClickAsync();
        
        provider.WaitForAssertion(() =>
        {
            provider.Find(".mud-alert").TextContent.Should().Contain(ApiErrorMessages.ValidationFailed);
            provider.Find(".mud-alert").TextContent.Should().Contain("Version is required");
        });
    }
    
    private static async Task SetFieldAsync(
        IRenderedComponent<MudDialogProvider> provider,
        string label,
        string? value)
    {
        var field = provider.FindComponents<MudTextField<string>>()
            .Single(f => f.Instance.Label == label);

        await provider.InvokeAsync(() =>
            field.Instance.ValueChanged.InvokeAsync(value));
    }
}