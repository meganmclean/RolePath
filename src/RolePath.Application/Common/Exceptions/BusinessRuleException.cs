namespace RolePath.Application.Common.Exceptions;

public abstract class BusinessRuleException : RolePathException
{
    public string? Field { get; }
    
    protected BusinessRuleException(string code, string message, string? field) : base(code, message)
    {
        Field = field;
    }
}