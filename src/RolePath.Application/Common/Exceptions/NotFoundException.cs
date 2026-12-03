namespace RolePath.Application.Common.Exceptions;

public abstract class NotFoundException : RolePathException
{
    protected NotFoundException(string code, string message) : base(code, message)
    {
    }
}