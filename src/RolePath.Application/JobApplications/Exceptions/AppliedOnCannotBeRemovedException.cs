using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class AppliedOnCannotBeRemovedException() : BusinessRuleException(ApiErrorCodes.AppliedOnCannotBeRemoved, "Applied on date cannot be removed.", field: nameof(UpdateJobApplicationCommand.AppliedOn)); 