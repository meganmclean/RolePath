namespace RolePath.Application.Common.Exceptions;

public abstract class ConflictException : RolePathException
{
    protected ConflictException(string code, string message) : base(code, message)
    {
    }
}