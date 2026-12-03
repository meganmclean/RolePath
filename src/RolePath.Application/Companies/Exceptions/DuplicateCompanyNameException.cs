using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.Companies.Exceptions;

public sealed class DuplicateCompanyNameException()
    : ConflictException(ApiErrorCodes.DuplicateCompanyName, "A company with this name already exists.");
