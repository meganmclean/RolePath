namespace RolePath.Application.Common.Exceptions;

public abstract class RolePathException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}