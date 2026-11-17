namespace RolePath.Application.Companies;

public sealed record CreateCompanyCommand(
    string Name, 
    string? WebsiteUrl,
    string? Location,
    string? Notes);