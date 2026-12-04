namespace RolePath.Application.Companies.Commands;

public sealed record UpdateCompanyCommand(
    string Name,
    string? WebsiteUrl,
    string? Location,
    string? Notes);