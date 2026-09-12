namespace OkrManagement.Core.Utilities.Results
{
    public class SuccessDataResult<T> : DataResult<T>
    {
        public SuccessDataResult(T data, string message, object?[]? messageArgs = null)
            : base(data, true, message, messageArgs)
        {

        }

        public SuccessDataResult(T data) : base(data, true)
        {

        }

        public SuccessDataResult(string message) : base(default!, true, message)
        {

        }

        public SuccessDataResult() : base(default!, true)
        {

        }
    }
}
