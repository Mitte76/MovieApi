namespace MovieServiceContracts.Results
{
    /// <summary>
    /// Represents either a successful service result or a service error.
    /// </summary>
    /// <typeparam name="T">The type of the successful result value.</typeparam>
    public sealed class ServiceResult<T>
    {
        private ServiceResult(bool isSuccess, T? value, ServiceError? error)
        {
            IsSuccess = isSuccess;
            Value = value;
            Error = error;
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
        /// Gets the error returned by a failed operation.
        /// </summary>
        public ServiceError? Error { get; }

        /// <summary>
        /// Creates a successful result containing the specified value.
        /// </summary>
        /// <param name="value">The value returned by the operation.</param>
        /// <returns>A successful service result.</returns>
        public static ServiceResult<T> Success(T value) => new(true, value, null);

        /// <summary>
        /// Creates a failed result containing the specified error.
        /// </summary>
        /// <param name="error">The error describing the failure.</param>
        /// <returns>A failed service result.</returns>
        public static ServiceResult<T> Failure(ServiceError error) => new(false, default, error);
    }
}
