namespace RolePath.Domain.Configuration;

public class Jwt
{
    public const string SectionName = "Jwt";
    
    public string Issuer { get; set; }
    public string Audience { get; set; }
    public int LifetimeMinutes { get; set; }
    public string PrivateKeyPath { get; set; }
    public string PublicKeyPath { get; set; }
}