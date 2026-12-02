namespace RolePath.Application.JobApplications.Exceptions;

public sealed class InvalidJobApplicationException : Exception
{
    public InvalidJobApplicationException(string message) : base(message)
    {
    }
}