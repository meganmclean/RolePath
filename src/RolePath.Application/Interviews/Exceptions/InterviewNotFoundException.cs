using RolePath.Application.Common;
using RolePath.Application.Common.Exceptions;

namespace RolePath.Application.Interviews.Exceptions;

public class InterviewNotFoundException : NotFoundException
{
    public InterviewNotFoundException(string code, string message) : base(ApiErrorCodes.InterviewNotFound, "The interview was not found.")
    {
    }
}