namespace Auth0rize.Domain.Exceptions;

public class ForbiddenException : DomainException
{
    public ForbiddenException()
        : base("FORBIDDEN", "You do not have permission to perform this action.")
    {
    }

    public ForbiddenException(string message)
        : base("FORBIDDEN", message)
    {
    }
}
