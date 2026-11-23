using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.Companies;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Identity;
using RolePath.Infrastructure.Persistence;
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

        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");
        
        context.Companies.AddRange(
            CreateCompany(user1.Id, "Nike"),
            CreateCompany(user2.Id, "Lego"));

        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);

        var result = await service.GetAllAsync(user1.Id);
        
        result.Should().ContainSingle().Which.Name.Should().Be("Nike");
    }

    [Fact]
    public async Task GetAllAsync_WhenUserOwnsNoCompanies_ShouldReturnEmptyList()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");
        
        var company = CreateCompany(user2.Id, "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var result = await service.GetAllAsync(user1.Id);
        
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompanyExists_ShouldReturnCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var company = CreateCompany(user.Id,  "Nike");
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

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var service = new CompanyService(context);

        var result = await service.GetByIdAsync(Guid.NewGuid(), user.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompanyBelongsToAnotherUser_ShouldReturnNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        
        var context = database.DbContext;

        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");

        var company = CreateCompany(user1.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);

        var result = await service.GetByIdAsync(company.Id, user2.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ShouldPersistCompany()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");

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

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var company1 = CreateCompany(user.Id,  "Nike");
        context.Companies.Add(company1);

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

        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");
        
        context.Companies.Add(CreateCompany(user1.Id,  "Nike"));
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new CreateCompanyCommand("Nike", null, null, null);
        
        var result = await service.CreateAsync(command, user2.Id);

        var persistedCompanies = await context.Companies
            .AsNoTracking()
            .Where(c => c.NormalisedName == "NIKE")
            .ToListAsync();

        persistedCompanies.Should().HaveCount(2);
        persistedCompanies.Should().ContainSingle(c => c.UserId == user1.Id);
        persistedCompanies.Should().ContainSingle(c => c.UserId == user2.Id && c.Id == result.Id);
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_ShouldPersistChanges()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var company = CreateCompany(user.Id,  "Nike");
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
    public async Task UpdateAsync_WhenCompanyDoesNotExist_ShouldReturnNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Nike",  "https://nike.com", "Perth", "Test Notes");
        
        var result = await service.UpdateAsync(Guid.NewGuid(), command, user.Id);
        
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_WhenCompanyBelongsToAnotherUser_ShouldReturnNull()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;
        
        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");
        
        var company = CreateCompany(user1.Id,  "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        var command = new UpdateCompanyCommand("Lego", "https://Lego.com", "Sydney", "My Notes");

        var result = await service.UpdateAsync(company.Id, command, user2.Id);
        
        result.Should().BeNull();
        
        var persistedCompany = await context.Companies
            .AsNoTracking()
            .SingleAsync(c => c.Id == company.Id);
        
        persistedCompany.Name.Should().Be("Nike");
        persistedCompany.UserId.Should().Be(user1.Id);
    }

    [Theory]
    [InlineData("Nike")]
    [InlineData("NIKE")]
    [InlineData(" Nike ")]
    public async Task UpdateAsync_WhenNormalisedNameAlreadyExists_ShouldThrowDuplicateCompanyNameException(string name)
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var nikeCompany = CreateCompany(user.Id,  "Nike");
        var legoCompany = CreateCompany(user.Id,  "Lego");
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

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var company = CreateCompany(user.Id,  "Nike");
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

        var user = await SeedUserAsync(context, "user1@example.com");
        
        var company = CreateCompany(user.Id, "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var result = await service.DeleteAsync(company.Id, user.Id);
        
        result.Should().BeTrue();
        
        var exists = await context.Companies
            .AsNoTracking()
            .AnyAsync(c => c.Id == company.Id );

        exists.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyDoesNotExist_ShouldReturnFalse()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user = await SeedUserAsync(context, "user1@example.com");
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var result = await service.DeleteAsync(Guid.NewGuid(), user.Id);
        
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WhenCompanyBelongsToAnotherUser_ShouldReturnFalse()
    {
        await using var database = await SqliteTestDbContextFactory.CreateAsync();
        var context = database.DbContext;

        var user1 = await SeedUserAsync(context, "user1@example.com");
        var user2 = await SeedUserAsync(context, "user2@example.com");
        
        var company = CreateCompany(user1.Id, "Nike");
        context.Companies.Add(company);
        
        await context.SaveChangesAsync();
        
        var service = new CompanyService(context);
        
        var result = await service.DeleteAsync(company.Id, user2.Id);
        
        result.Should().BeFalse();
        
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

        var user = await SeedUserAsync(context);
        
        var company = CreateCompany(user.Id, "Nike");
        context.Companies.Add(company);

        context.JobApplications.Add(new JobApplication
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = company.Id,
            JobTitle = "Test Title",
            ApplicationStatus = ApplicationStatus.Interested,
            SalaryPeriod = SalaryPeriod.Hourly,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            Version = Guid.NewGuid()
        });
        await context.SaveChangesAsync();

        var service = new CompanyService(context);

        var act = () => service.DeleteAsync(company.Id, user.Id);
        
        await act.Should().ThrowAsync<CompanyHasApplicationsException>();
        
        var companyExists = await context.Companies
            .AsNoTracking()
            .AnyAsync(c => c.Id == company.Id);

        companyExists.Should().BeTrue();
    }
    
    private static Company CreateCompany(string userId, string name)
    {
        var now = DateTime.UtcNow;

        return new Company
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalisedName = name.ToUpperInvariant(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }
    
    private static ApplicationUser CreateTestUser(string email) =>
        new()
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };

    private static async Task<ApplicationUser> SeedUserAsync(ApplicationDbContext context,
        string email = "user@example.com")
    {
        var user = CreateTestUser(email);
        
        context.Users.Add(user);
        await context.SaveChangesAsync();
        
        return user;
    }
}