namespace RolePath.Application.Companies;

public class DuplicateCompanyNameException : Exception
{
    public DuplicateCompanyNameException() : base("A company with this name already exists.")
    {
    }
}