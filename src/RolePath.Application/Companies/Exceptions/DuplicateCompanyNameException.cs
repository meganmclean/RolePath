namespace RolePath.Application.Companies;

public sealed class DuplicateCompanyNameException : Exception
{
    public DuplicateCompanyNameException() : base("A company with this name already exists.")
    {
    }
}