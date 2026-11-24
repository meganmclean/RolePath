namespace RolePath.Application.Companies.Responses;

public sealed record CompanyResponse(
    Guid Id,
    string Name,
    string? WebsiteUrl,
    string? Location,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
