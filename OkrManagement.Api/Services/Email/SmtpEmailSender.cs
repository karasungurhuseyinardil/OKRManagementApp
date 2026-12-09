using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services.Email
{
    /// <summary>Sends through an SMTP server, for hosts that allow outgoing SMTP.</summary>
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailOptions _options;

        public SmtpEmailSender(IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            var smtp = _options.Smtp;

            using var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                EnableSsl = smtp.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrEmpty(smtp.Username))
            {
                client.Credentials = new NetworkCredential(smtp.Username, smtp.Password);
            }

            using var mail = new MailMessage
            {
                From = new MailAddress(_options.From),
                Subject = message.Subject,
                Body = message.Body,
                IsBodyHtml = false
            };
            mail.To.Add(message.To);

            await client.SendMailAsync(mail, cancellationToken);
        }
    }
}
