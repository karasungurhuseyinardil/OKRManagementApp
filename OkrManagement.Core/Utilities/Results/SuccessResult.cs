namespace OkrManagement.Core.Utilities.Results
{
    public class SuccessResult : Result
    {
        public SuccessResult(string message, object?[]? messageArgs = null)
            : base(true, message, messageArgs)
        {

        }

        public SuccessResult() : base(true)
        {

        }
    }
}
