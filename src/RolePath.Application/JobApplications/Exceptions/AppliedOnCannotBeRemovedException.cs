using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;
using RolePath.Application.JobApplications.Commands;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class AppliedOnCannotBeRemovedException() : BusinessRuleException(ApiErrorCodes.AppliedOnCannotBeRemoved, "A withdrawn application that was submitted must keep its applied date.", field: nameof(UpdateJobApplicationCommand.AppliedOn)); 
