using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services.Email
{
    /// <summary>Sends through Resend's HTTPS API, which works where SMTP ports are blocked.</summary>
    public class ResendEmailSender : IEmailSender
    {
        private readonly HttpClient _http;
        private readonly EmailOptions _options;

        public ResendEmailSender(HttpClient http, IOptions<EmailOptions> options)
        {
            _http = http;
            _options = options.Value;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
            {
                Content = JsonContent.Create(new
                {
                    from = _options.From,
                    to = new[] { message.To },
                    subject = message.Subject,
                    text = message.Body
                })
            };

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.Resend.ApiKey);
            // Resend refuses direct API calls that carry no User-Agent.
            request.Headers.UserAgent.ParseAdd("okr-management/1.0");

            using var response = await _http.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Resend refused the e-mail: {(int)response.StatusCode} {detail}");
            }
        }
    }
}
