namespace MovieServiceContracts.Results
{
    /// <summary>
    /// Describes an error returned by an application service.
    /// </summary>
    /// <param name="Type">The category of the error.</param>
    /// <param name="Message">A human-readable description of the error.</param>
    /// <param name="PropertyName">The related input property, when the error is a validation error.</param>
    public sealed record ServiceError(
        ServiceErrorType Type,
        string Message,
        string? PropertyName = null
    );
}
