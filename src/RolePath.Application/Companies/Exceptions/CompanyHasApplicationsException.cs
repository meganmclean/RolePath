using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.Companies.Exceptions;

public sealed class CompanyHasApplicationsException() : ConflictException(ApiErrorCodes.CompanyHasApplications,
    "The company cannot be deleted while it has job applications.");
