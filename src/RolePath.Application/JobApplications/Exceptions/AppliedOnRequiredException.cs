using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class AppliedOnRequiredException()
    : BusinessRuleException(ApiErrorCodes.AppliedOnRequired, "Applied on date is required.", null);