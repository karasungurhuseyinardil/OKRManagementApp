namespace OkrManagement.Business.Abstract
{
    /// <summary>One plain-text e-mail to one recipient.</summary>
    public sealed record EmailMessage(string To, string Subject, string Body);

    /// <summary>
    /// Sends e-mail through whichever provider the deployment configured. Throws
    /// when the provider refuses or cannot be reached; callers decide whether
    /// that matters to the person waiting on the request.
    /// </summary>
    public interface IEmailSender
    {
        Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
