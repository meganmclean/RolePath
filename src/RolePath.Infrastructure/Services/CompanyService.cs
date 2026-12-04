using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RolePath.Application.Companies;
using RolePath.Application.Companies.Commands;
using RolePath.Application.Companies.Exceptions;
using RolePath.Application.Companies.Queries;
using RolePath.Application.Companies.Responses;
using RolePath.Domain.Entities;
using RolePath.Infrastructure.Persistence;

namespace RolePath.Infrastructure.Services;

public class CompanyService : ICompanyService
{
    private static readonly Expression<Func<Company, CompanyResponse>>
        CompanyProjection = company => new CompanyResponse(
            company.Id,
            company.Name,
            company.WebsiteUrl,
            company.Location,
            company.Notes,
            company.CreatedAtUtc,
            company.UpdatedAtUtc);

    private readonly ApplicationDbContext _dbContext;

    public CompanyService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CompanyQuery query, string userId, CancellationToken ct = default)
    {
        var companies = _dbContext.Companies
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var normalisedSearch = CompanyNameNormaliser.Normalise(query.Search);
            companies = companies.Where(c => c.NormalisedName.Contains(normalisedSearch));
        }
        
        return await companies
            .OrderBy(c => c.Name)
            .Select(CompanyProjection)
            .ToListAsync(ct);
    }

    public async Task<CompanyResponse?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default)
    {
        return await _dbContext.Companies
            .AsNoTracking()
            .Where(c => c.Id == id && c.UserId == userId)
            .Select(CompanyProjection)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<CompanyResponse> CreateAsync(CreateCompanyCommand command, string userId,
        CancellationToken ct = default)
    {
        var name = command.Name.Trim();
        var normalisedName = CompanyNameNormaliser.Normalise(name);

        await EnsureUniqueNameAsync(userId, normalisedName, null, ct);

        var now = DateTime.UtcNow;

        var company = new Company
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            NormalisedName = normalisedName,
            WebsiteUrl = command.WebsiteUrl,
            Location = command.Location,
            Notes = command.Notes,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _dbContext.Companies.Add(company);

        await SaveChangesOrThrowDuplicateCompanyNameAsync(ct);

        return ToResponse(company);
    }

    public async Task<CompanyResponse> UpdateAsync(Guid id, UpdateCompanyCommand command, string userId,
        CancellationToken ct = default)
    {
        var company = await GetOwnedCompanyOrThrowAsync(id, userId, ct);

        var name = command.Name.Trim();
        var normalisedName = CompanyNameNormaliser.Normalise(name);

        await EnsureUniqueNameAsync(userId, normalisedName, id, ct);

        company.Name = name;
        company.NormalisedName = normalisedName;
        company.WebsiteUrl = command.WebsiteUrl;
        company.Location = command.Location;
        company.Notes = command.Notes;
        company.UpdatedAtUtc = DateTime.UtcNow;

        await SaveChangesOrThrowDuplicateCompanyNameAsync(ct);

        return ToResponse(company);
    }

    public async Task DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var company = await GetOwnedCompanyOrThrowAsync(id, userId, ct);

        var hasApplications = await _dbContext.JobApplications
            .AnyAsync(a => a.CompanyId == company.Id, ct);

        if (hasApplications)
            throw new CompanyHasApplicationsException();

        _dbContext.Remove(company);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CompanyNotFoundException();
        }
        catch (DbUpdateException ex) when (IsForeignKeyViolation(ex))
        {
            throw new CompanyHasApplicationsException();
        }
        
    }

    private async Task SaveChangesOrThrowDuplicateCompanyNameAsync(CancellationToken ct)
    {
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicateCompanyNameViolation(ex))
        {
            throw new DuplicateCompanyNameException();
        }
    }

    private async Task<Company> GetOwnedCompanyOrThrowAsync(Guid id, string userId, CancellationToken ct)
    {
        var company = await _dbContext.Companies
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);

        return company ?? throw new CompanyNotFoundException();
    }
    
    private async Task EnsureUniqueNameAsync(string userId, string normalisedName, Guid? excludedId,
        CancellationToken ct)
    {
        var duplicateExists = await _dbContext.Companies
            .AnyAsync(c =>
                    c.UserId == userId &&
                    c.NormalisedName == normalisedName &&
                    (!excludedId.HasValue || c.Id != excludedId.Value),
                ct);

        if (duplicateExists)
            throw new DuplicateCompanyNameException();
    }

    private static CompanyResponse ToResponse(Company company)
    {
        return new CompanyResponse(
            company.Id,
            company.Name,
            company.WebsiteUrl,
            company.Location,
            company.Notes,
            company.CreatedAtUtc,
            company.UpdatedAtUtc);
    }

    private static bool IsForeignKeyViolation(DbUpdateException exception)
    {
        // Deleting a company with applications violates JobApplications.CompanyId.
        // SQLite reports 787 (SQLITE_CONSTRAINT_FOREIGNKEY) for normal FK checks,
        // but 1811 (SQLITE_CONSTRAINT_TRIGGER) for ON DELETE RESTRICT, which it
        // enforces via an internal trigger. 1811 covers any error raised from a
        // trigger, so the message check confirms it really is an FK failure.
        return exception.InnerException is SqliteException
               {
                   SqliteErrorCode: 19,
                   SqliteExtendedErrorCode: 787 or 1811
               } sqliteException
               && sqliteException.Message.Contains(
                   "FOREIGN KEY constraint failed",
                   StringComparison.Ordinal);
    }
    
    private static bool IsDuplicateCompanyNameViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqliteException
               {
                   SqliteErrorCode: 19,
                   SqliteExtendedErrorCode: 2067
               } sqliteException
               && sqliteException.Message.Contains(
                   "Companies.UserId, Companies.NormalisedName",
                   StringComparison.Ordinal);
    }
}