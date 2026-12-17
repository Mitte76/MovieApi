namespace MovieServiceContracts.Results
{
    /// <summary>
    /// Represents either a successful service result or a service error.
    /// </summary>
    /// <typeparam name="T">The type of the successful result value.</typeparam>
    public sealed class ServiceResult<T>
    {
        private ServiceResult(bool isSuccess, T? value, IReadOnlyList<ServiceError> errors)
        {
            IsSuccess = isSuccess;
            Value = value;
            Errors = errors;
            Error = errors.FirstOrDefault();
        }

        /// <summary>
        /// Gets whether the service operation succeeded.
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// Gets the value returned by a successful operation.
        /// </summary>
        public T? Value { get; }

        /// <summary>
        /// Gets the first error returned by a failed operation.
        /// </summary>
        public ServiceError? Error { get; }

        /// <summary>
        /// Gets all errors returned by a failed operation.
        /// </summary>
        public IReadOnlyList<ServiceError> Errors { get; }

        /// <summary>
        /// Creates a successful result containing the specified value.
        /// </summary>
        /// <param name="value">The value returned by the operation.</param>
        /// <returns>A successful service result.</returns>
        public static ServiceResult<T> Success(T value) => new(true, value, []);

        /// <summary>
        /// Creates a failed result containing the specified errors.
        /// </summary>
        /// <param name="errors">The errors describing the failure.</param>
        /// <returns>A failed service result.</returns>
        public static ServiceResult<T> Failure(params ServiceError[] errors)
        {
            ArgumentOutOfRangeException.ThrowIfZero(errors.Length);
            return new(false, default, errors);
        }
    }
}
