namespace RolePath.Application.Companies.Exceptions;

public sealed class CompanyNotFoundException : Exception
{
    public CompanyNotFoundException() : base("The company was not found.")
    {
    }
}