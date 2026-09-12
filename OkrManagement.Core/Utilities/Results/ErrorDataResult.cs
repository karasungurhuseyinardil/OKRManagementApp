namespace OkrManagement.Core.Utilities.Results
{
    public class ErrorDataResult<T> : DataResult<T>, IErrorResult
    {
        public ErrorDataResult(T data, string message, int statusCode, object?[]? messageArgs = null)
            : base(data, false, message, messageArgs)
        {
            StatusCode = statusCode;
        }

        public ErrorDataResult(T data, int statusCode)
            : base(data, false)
        {
            StatusCode = statusCode;
        }

        public ErrorDataResult(string message, int statusCode, object?[]? messageArgs = null)
            : base(default!, false, message, messageArgs)
        {
            StatusCode = statusCode;
        }

        public ErrorDataResult(int statusCode)
            : base(default!, false)
        {
            StatusCode = statusCode;
        }

        public int StatusCode { get; }
    }
}
