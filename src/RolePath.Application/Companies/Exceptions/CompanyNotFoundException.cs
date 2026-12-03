using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.Companies.Exceptions;

public sealed class CompanyNotFoundException()
    : NotFoundException(ApiErrorCodes.CompanyNotFound, "The company was not found.");