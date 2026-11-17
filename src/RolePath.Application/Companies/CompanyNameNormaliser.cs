namespace RolePath.Application.Companies;

public static class CompanyNameNormaliser
{
    public static string Normalise(string name)
    {
        return name.Trim().ToUpperInvariant();
    }
}