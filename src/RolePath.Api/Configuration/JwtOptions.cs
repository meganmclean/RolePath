namespace RolePath.Api.Configuration;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string PublicKeyPath { get; set; } =  string.Empty;
}