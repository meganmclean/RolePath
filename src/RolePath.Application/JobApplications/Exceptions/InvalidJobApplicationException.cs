namespace RolePath.Application.JobApplications.Exceptions;

public class InvalidJobApplicationException : Exception
{
    public InvalidJobApplicationException(string message) : base(message)
    {
    }
}
