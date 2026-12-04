namespace RolePath.Application.Companies.Commands;

public sealed record CreateCompanyCommand(
    string Name,
    string? WebsiteUrl,
    string? Location,
    string? Notes);