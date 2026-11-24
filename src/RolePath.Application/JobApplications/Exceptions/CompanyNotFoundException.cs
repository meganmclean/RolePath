namespace RolePath.Application.Common.Exceptions;

public class CompanyNotFoundException : Exception
{
    public CompanyNotFoundException() : base("The job application cannot be created because the Company does not exist")
    {
        
    }
}