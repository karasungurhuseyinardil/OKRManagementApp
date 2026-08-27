namespace OkrManagement.Core.Utilities.Results
{
    public class ErrorResult : Result, IErrorResult
    {
        /// <summary>Used when a caller does not state a status code.</summary>
        public const int DefaultStatusCode = 500;

        public ErrorResult(string message, int statusCode) : base(false, message)
        {
            StatusCode = statusCode;
        }

        public ErrorResult(string message) : this(message, DefaultStatusCode)
        {
        }

        public ErrorResult() : this(string.Empty, DefaultStatusCode)
        {
        }

        public int StatusCode { get; }
    }
}
