using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class JobApplicationNotFoundException() : NotFoundException(ApiErrorCodes.JobApplicationNotFound,
    "The job application was not found.");
