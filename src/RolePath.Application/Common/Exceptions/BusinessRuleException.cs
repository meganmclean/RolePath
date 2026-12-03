namespace RolePath.Application.Common.Exceptions;

public abstract class BusinessRuleException : RolePathException
{
    protected BusinessRuleException(string code, string message, string? field) : base(code, message)
    {
    }
}