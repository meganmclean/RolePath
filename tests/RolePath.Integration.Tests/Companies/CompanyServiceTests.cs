using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.JobApplications.Exceptions;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Services;
using RolePath.Integration.Tests.Infrastructure;

namespace RolePath.Integration.Tests.Companies;

public class CompanyServiceTests
{
    [Fact]
    public async Task GetAllAsync_ShouldReturnOnlyOwnedCompanies()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();

        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");
        
        context.Companies.AddRange(
            CompanyTestData.Create(user.Id, "Nike"),
            CompanyTestData.Create(otherUser.Id, "Lego"));

        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);

        var result = await service.GetAllAsync(null, user.Id);
        
        result.Should().ContainSingle().Which.Name.Should().Be("Nike");
    }

    [Fact]
    public async Task GetAllAsync_WhenUserOwnsNoCompanies_ShouldReturnEmptyList()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");
        
        context.Companies.Add(CompanyTestData.Create(otherUser.Id, "Nike"));
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var result = await service.GetAllAsync(null, user.Id);
        
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompanyExists_ShouldReturnCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var company = CompanyTestData.Create(user.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);

        var result = await service.GetByIdAsync(company.Id, user.Id);

        result.Should().NotBeNull();
        result.Name.Should().Be("Nike");
        result.Id.Should().Be(company.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompanyDoesNotExist_ShouldReturnNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var service = new CompanyService(context);

        var result = await service.GetByIdAsync(Guid.NewGuid(), user.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompanyBelongsToAnotherUser_ShouldReturnNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");

        var company = CompanyTestData.Create(user.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);

        var result = await service.GetByIdAsync(company.Id, otherUser.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ShouldPersistCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");

        var service = new CompanyService(context);
        
        var command = new CreateCompanyCommand("Nike", "https://nike.com", "Perth", "Test Notes");

        var result = await service.CreateAsync(command, user.Id);
        
        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == result.Id);
        
        persistedCompany.Id.Should().Be(result.Id);
        persistedCompany.UserId.Should().Be(user.Id);
        persistedCompany.Name.Should().Be(command.Name);
        persistedCompany.NormalisedName.Should().Be("NIKE");
        persistedCompany.WebsiteUrl.Should().Be(command.WebsiteUrl);
        persistedCompany.Location.Should().Be(command.Location);
        persistedCompany.Notes.Should().Be(command.Notes);
    }
    
    [Theory]
    [InlineData("Nike")]
    [InlineData("NIKE")]
    [InlineData(" Nike ")]
    [InlineData("nike")]
    public async Task CreateAsync_WhenNormalisedNameAlreadyExists_ShouldThrowDuplicateCompanyNameException(string name)
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        context.Companies.Add(CompanyTestData.Create(user.Id,  "Nike"));

        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var act = () => service.CreateAsync(
            new CreateCompanyCommand(name,null, null, null), 
            user.Id);
        
        await act.Should().ThrowAsync<DuplicateCompanyNameException>();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExistsForAnotherUser_ShouldCreateCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");
        
        context.Companies.Add(CompanyTestData.Create(user.Id,  "Nike"));
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new CreateCompanyCommand("Nike", null, null, null);
        
        var result = await service.CreateAsync(command, otherUser.Id);

        var persistedCompanies = await context.Companies
            .AsNoTracking()
            .Where(c => c.NormalisedName == "NIKE")
            .ToListAsync();

        persistedCompanies.Should().HaveCount(2);
        persistedCompanies.Should().ContainSingle(c => c.UserId == user.Id);
        persistedCompanies.Should().ContainSingle(c => c.UserId == otherUser.Id && c.Id == result.Id);
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_ShouldPersistChanges()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var company = CompanyTestData.Create(user.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Lego ",  "https://nike.com", "Perth", "Test Notes");
        
        var beforeUtc = DateTime.UtcNow;
        
        var result = await service.UpdateAsync(company.Id, command, user.Id);
        
        result.Should().NotBeNull();
        
        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == company.Id);
        
        persistedCompany.Should().NotBeNull();
        persistedCompany.Id.Should().Be(company.Id);
        persistedCompany.Name.Should().Be("Lego");
        persistedCompany.WebsiteUrl.Should().Be("https://nike.com");
        persistedCompany.Location.Should().Be("Perth");
        persistedCompany.Notes.Should().Be("Test Notes");
        persistedCompany.CreatedAtUtc.Should().Be(company.CreatedAtUtc);
        persistedCompany.UpdatedAtUtc.Should().BeOnOrAfter(beforeUtc);
    }

    [Fact]
    public async Task UpdateAsync_WhenCompanyDoesNotExist_ShouldThrowCompanyNotFound()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Nike",  "https://nike.com", "Perth", "Test Notes");
        
        var act = () => service.UpdateAsync(Guid.NewGuid(), command, user.Id);
        
        await act.Should().ThrowAsync<CompanyNotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_WhenCompanyBelongsToAnotherUser_ShouldThrowCompnayNotFound()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");
        
        var company = CompanyTestData.Create(user.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Lego", "https://Lego.com", "Sydney", "My Notes");

        Func<Task> act = () => service.UpdateAsync(company.Id, command, otherUser.Id);
        
        await act.Should().ThrowAsync<CompanyNotFoundException>();
        
        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == company.Id);
        
        persistedCompany.Name.Should().Be("Nike");
        persistedCompany.UserId.Should().Be(user.Id);
    }

    [Theory]
    [InlineData("Nike")]
    [InlineData("NIKE")]
    [InlineData(" Nike ")]
    public async Task UpdateAsync_WhenNormalisedNameAlreadyExists_ShouldThrowDuplicateCompanyNameException(string name)
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var nikeCompany = CompanyTestData.Create(user.Id,  "Nike");
        var legoCompany = CompanyTestData.Create(user.Id,  "Lego");
        context.Companies.AddRange(nikeCompany, legoCompany);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command =  new UpdateCompanyCommand(name, null, null, null);
        
        var act = () => service.UpdateAsync(legoCompany.Id, command, user.Id);
        
        await act.Should().ThrowAsync<DuplicateCompanyNameException>();
        
        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == legoCompany.Id);
        
        persistedCompany.Name.Should().Be("Lego");
        persistedCompany.NormalisedName.Should().Be("LEGO");
    }

    [Fact]
    public async Task UpdateAsync_WhenNameIsUnchanged_ShouldUpdateCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var company = CompanyTestData.Create(user.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Nike", "https://somewebsite.com", "Sydney", "My notes");
        
        var result = await service.UpdateAsync(company.Id, command, user.Id);
        
        result.Should().NotBeNull();

        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == company.Id);
        
        persistedCompany.Name.Should().Be("Nike");
        persistedCompany.WebsiteUrl.Should().Be("https://somewebsite.com");
        persistedCompany.Location.Should().Be("Sydney");
        persistedCompany.Notes.Should().Be("My notes");
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyExists_ShouldDeleteCompanyAndReturnTrue()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var company = CompanyTestData.Create(user.Id, "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        await service.DeleteAsync(company.Id, user.Id);
        
        var exists = await context.Companies
            .AsNoTracking()
            .AnyAsync(c => c.Id == company.Id );

        exists.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyDoesNotExist_ShouldThrowCompanyDoesNotExist()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var act = () => service.DeleteAsync(Guid.NewGuid(), user.Id);
        
        await act.Should().ThrowAsync<CompanyNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyBelongsToAnotherUser_ShouldThrowCompanyDoesNotExist()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        var otherUser = await UserTestSeeder.SeedAsync(context, "other@example.com");
        
        var company = CompanyTestData.Create(user.Id, "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var act = () => service.DeleteAsync(company.Id, otherUser.Id);
        
        await act.Should().ThrowAsync<CompanyNotFoundException>();
        
        var exists = await context.Companies
            .AsNoTracking()
            .AnyAsync(c => c.Id == company.Id);
        
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyHasApplications_ShouldThrowCompanyHasApplicationsException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(context, "user@example.com");
        
        var company = await CompanyTestSeeder.SeedAsync(context, user.Id, "Nike");

        await JobApplicationTestSeeder.SeedAsync(context, user.Id, company.Id, "Software Developer");
        
        var service = new CompanyService(context);

        var act = () => service.DeleteAsync(company.Id, user.Id);
        
        await act.Should().ThrowAsync<CompanyHasApplicationsException>();
        
        var companyExists = await context.Companies
            .AsNoTracking()
            .AnyAsync(c => c.Id == company.Id);

        companyExists.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateNameIsSavedAfterPreCheck_ShouldThrowDuplicateCompanyNameException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var otherRequestContext = database.DbContext;

        var user = await UserTestSeeder.SeedAsync(otherRequestContext, "user1@example.com");

        // Another request commits "Nike" after our pre-check passed,
        // but before our insert reaches the database.
        await using var race = database.CreateRace(
            context => new CompanyService(context),
            async ct =>
            {
                otherRequestContext.Companies.Add(CompanyTestData.Create(user.Id, "Nike"));
                await otherRequestContext.SaveChangesAsync(ct);
            });

        var exception = await race.ActAsync(service => service.CreateAsync(
            new CreateCompanyCommand("Nike", null, null, null),
            user.Id));

        exception.Should().BeOfType<DuplicateCompanyNameException>();

        (await otherRequestContext.Companies.CountAsync(c => c.UserId == user.Id))
            .Should().Be(1);
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateNameIsSavedAfterPreCheck_ShouldThrowDuplicateCompanyNameException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var otherRequestContext = database.DbContext;
        
        var user = await UserTestSeeder.SeedAsync(otherRequestContext, "user@example.com");
        
        var lego = CompanyTestData.Create(user.Id, "Lego");
        otherRequestContext.Companies.Add(lego);
        await otherRequestContext.SaveChangesAsync();

        // Another request creates "Nike" after our pre-check passed,
        // but before our rename reaches the database.
        await using var race = database.CreateRace(
            context => new CompanyService(context),
            async ct =>
            {
                otherRequestContext.Companies.Add(CompanyTestData.Create(user.Id, "Nike"));
                await otherRequestContext.SaveChangesAsync(ct);
            });
        
        var exception = await race.ActAsync(service => service.UpdateAsync(lego.Id, new UpdateCompanyCommand("Nike", null, null, null), user.Id));

        exception.Should().BeOfType<DuplicateCompanyNameException>();

        var companies = await otherRequestContext.Companies
            .AsNoTracking()
            .Where(c => c.UserId == user.Id)
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();
        
        companies.Should().Equal("Lego", "Nike");
    }

    [Fact]
    public async Task DeleteAsync_WhenApplicationIsAddedAfterPreCheck_ShouldThrowCompanyHasApplicationsException()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var otherRequestContext = database.DbContext;
        
        var user = await UserTestSeeder.SeedAsync(otherRequestContext, "user@example.com");
        
        var nike = await CompanyTestSeeder.SeedAsync(otherRequestContext, user.Id, "Nike");

        await using var race = database.CreateRace(
            context => new CompanyService(context),
            async ct =>
            {
                otherRequestContext.JobApplications.Add(JobApplicationTestData.Create(user.Id, nike.Id));
                await otherRequestContext.SaveChangesAsync(ct);
            });
        
        var exception = await race.ActAsync(service => service.DeleteAsync(nike.Id, user.Id));
        
        exception.Should().BeOfType<CompanyHasApplicationsException>();
        
        var persistedCompany = await otherRequestContext.Companies
            .AsNoTracking()
            .Include(c => c.JobApplications)
            .FirstOrDefaultAsync(c => c.Id == nike.Id);

        persistedCompany.Should().NotBeNull();
        persistedCompany.JobApplications.Should().HaveCount(1);
    }
}