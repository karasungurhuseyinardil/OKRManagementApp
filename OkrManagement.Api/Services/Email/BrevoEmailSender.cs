using System.Net.Mail;
using Microsoft.Extensions.Options;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services.Email
{
    /// <summary>
    /// Sends through Brevo's HTTPS API. Brevo accepts a single verified sender
    /// address, so it works without a domain of our own, and over HTTPS where
    /// SMTP ports are blocked.
    /// </summary>
    public class BrevoEmailSender : IEmailSender
    {
        public const string Endpoint = "https://api.brevo.com/v3/smtp/email";

        private readonly HttpClient _http;
        private readonly EmailOptions _options;

        public BrevoEmailSender(HttpClient http, IOptions<EmailOptions> options)
        {
            _http = http;
            _options = options.Value;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            // Email:From may carry a display name: "OKR Management <me@example.com>".
            var from = new MailAddress(_options.From);

            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = JsonContent.Create(new
                {
                    sender = string.IsNullOrWhiteSpace(from.DisplayName)
                        ? (object)new { email = from.Address }
                        : new { email = from.Address, name = from.DisplayName },
                    to = new[] { new { email = message.To } },
                    subject = message.Subject,
                    textContent = message.Body
                })
            };

            request.Headers.Add("api-key", _options.Brevo.ApiKey);
            request.Headers.Accept.ParseAdd("application/json");

            using var response = await _http.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Brevo refused the e-mail: {(int)response.StatusCode} {detail}");
            }
        }
    }
}
