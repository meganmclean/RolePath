namespace RolePath.Application.Common.Exceptions;

public sealed class ConcurrencyConflictException() : ConflictException(ApiErrorCodes.ConcurrencyConflict,
    "The record was changed by someone else since it was loaded.");
