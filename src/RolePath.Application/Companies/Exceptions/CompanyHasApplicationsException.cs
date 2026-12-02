namespace RolePath.Application.Companies;

public sealed class CompanyHasApplicationsException : Exception
{
    public CompanyHasApplicationsException() : base("The company cannot be deleted while it has job applications.")
    {
    }
}