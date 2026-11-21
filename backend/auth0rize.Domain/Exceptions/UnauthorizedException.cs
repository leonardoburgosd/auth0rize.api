namespace Auth0rize.Domain.Exceptions;

public class UnauthorizedException : DomainException
{
    public UnauthorizedException()
        : base("UNAUTHORIZED", "Authentication is required.")
    {
    }

    public UnauthorizedException(string message)
        : base("UNAUTHORIZED", message)
    {
    }
}
