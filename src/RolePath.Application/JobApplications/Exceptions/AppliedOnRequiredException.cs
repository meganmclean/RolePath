using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class AppliedOnRequiredException()
    : BusinessRuleException(ApiErrorCodes.AppliedOnRequired, "An applied date is required for this status.", nameof(UpdateJobApplicationCommand.AppliedOn));
