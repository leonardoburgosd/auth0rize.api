namespace Auth0rize.Domain.Exceptions;

public class ValidationException : DomainException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("VALIDATION", "One or more validation errors occurred.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }

    public ValidationException(string field, string error)
        : base("VALIDATION", $"Validation failed for '{field}': {error}.")
    {
        Errors = new Dictionary<string, string[]> { { field, [error] } };
    }
}
