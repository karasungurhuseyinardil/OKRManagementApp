using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services.Email
{
    /// <summary>
    /// Stands in when no provider is configured. Nothing leaves the machine. In
    /// Development the message is written to the log, so the reset flow can be
    /// tried locally; anywhere else only the fact that it was dropped is logged,
    /// because the message carries a working reset link.
    /// </summary>
    public class UnconfiguredEmailSender : IEmailSender
    {
        private readonly ILogger<UnconfiguredEmailSender> _logger;
        private readonly IHostEnvironment _environment;

        public UnconfiguredEmailSender(ILogger<UnconfiguredEmailSender> logger, IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogInformation("E-mail is not configured. Would have sent to {To}: {Subject}\n{Body}",
                    message.To, message.Subject, message.Body);
            }
            else
            {
                _logger.LogWarning("E-mail is not configured (Email:Provider); a message was not sent.");
            }

            return Task.CompletedTask;
        }
    }
}
