using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.Interviews.Exceptions;

public sealed class InterviewNotFoundException : NotFoundException
{
    public InterviewNotFoundException() : base(ApiErrorCodes.InterviewNotFound, "The interview was not found.")
    {
    }
}