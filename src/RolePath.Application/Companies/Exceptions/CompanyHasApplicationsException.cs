namespace RolePath.Application.Companies;

public class CompanyHasApplicationsException : Exception
{
    public CompanyHasApplicationsException() : base("The company cannot be deleted while it has job applications.")
    {
        
    }
}