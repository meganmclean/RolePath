using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.FollowUps.Exceptions;

public sealed class FollowUpNotFoundException : NotFoundException
{
    public FollowUpNotFoundException() : base(ApiErrorCodes.FollowUpNotFound, "The follow-up was not found.")
    {
    }
}