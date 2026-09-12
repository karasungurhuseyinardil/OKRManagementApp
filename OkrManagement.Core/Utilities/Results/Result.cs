namespace OkrManagement.Core.Utilities.Results
{
    public class Result : IResult
    {
        public Result(bool success, string message, object?[]? messageArgs = null) : this(success)
        {
            Message = message;
            MessageArgs = messageArgs;
        }

        public Result(bool success)
        {
            Success = success;
        }

        public bool Success { get; }
        public string Message { get; } = string.Empty;
        public IReadOnlyList<object?>? MessageArgs { get; }
    }
}
