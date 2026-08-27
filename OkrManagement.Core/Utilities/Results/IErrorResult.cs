namespace OkrManagement.Core.Utilities.Results
{
    /// <summary>
    /// Implemented by every failed result so callers can read the intended HTTP
    /// status code without knowing whether the result carries data.
    /// </summary>
    public interface IErrorResult : IResult
    {
        int StatusCode { get; }
    }
}
