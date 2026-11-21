namespace Auth0rize.Domain.Exceptions;

public class ConflictException : DomainException
{
    public ConflictException(string message)
        : base("CONFLICT", message)
    {
    }

    public ConflictException(string entity, string detail)
        : base("CONFLICT", $"{entity} conflict: {detail}.")
    {
    }
}
