namespace RolePath.Application.Common.Exceptions;

public sealed class ConcurrencyConflictException : ConflictException
{
    public ConcurrencyConflictException() : base(ApiErrorCodes.ConcurrencyConflict, "The record was changed by someone else since it was loaded.")
    {
    }
}