namespace RolePath.Application.Companies;

public sealed record UpdateCompanyCommand(
    string Name, 
    string? WebsiteUrl,
    string? Location,
    string? Notes);