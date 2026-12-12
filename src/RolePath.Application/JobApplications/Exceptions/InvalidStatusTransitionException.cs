using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;
using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Exceptions;

public sealed class InvalidStatusTransitionException : ConflictException
{
    public InvalidStatusTransitionException(ApplicationStatus from, ApplicationStatus to)
        : base(ApiErrorCodes.InvalidStatusTransition, $"Cannot change status from {from} to {to}.")
    {
    }
}