namespace MediCare.Common.Exceptions;

/// <summary>
/// Carries field-level validation errors (field name to messages) so the API can report every problem in a
/// request at once, as HTTP 400, instead of failing on the first one.
/// </summary>
public class ValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(string message) : base(message)
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }
}