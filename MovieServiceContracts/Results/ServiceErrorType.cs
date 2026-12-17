namespace MovieServiceContracts.Results
{
    /// <summary>
    /// Defines the categories of errors that a service can return.
    /// </summary>
    public enum ServiceErrorType
    {
        /// <summary>
        /// The supplied data is invalid.
        /// </summary>
        Validation,

        /// <summary>
        /// The requested resource does not exist.
        /// </summary>
        NotFound,

        /// <summary>
        /// The operation conflicts with the current resource state.
        /// </summary>
        Conflict,
    }
}
