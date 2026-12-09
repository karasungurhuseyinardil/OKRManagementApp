namespace OkrManagement.Api.Services.Email
{
    /// <summary>The <c>Email</c> configuration section: who sends, and through what.</summary>
    public sealed class EmailOptions
    {
        public const string SectionName = "Email";

        /// <summary>
        /// <c>Resend</c> (HTTPS API), <c>Smtp</c>, or empty for none. Render's free
        /// plan blocks outgoing SMTP ports, so a deployment there needs Resend.
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>The sender, e.g. <c>OKR Management &lt;no-reply@example.com&gt;</c>.</summary>
        public string From { get; set; } = string.Empty;

        public ResendSettings Resend { get; set; } = new();

        public SmtpSettings Smtp { get; set; } = new();

        public sealed class ResendSettings
        {
            public string ApiKey { get; set; } = string.Empty;
        }

        public sealed class SmtpSettings
        {
            public string Host { get; set; } = string.Empty;
            public int Port { get; set; } = 587;
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public bool EnableSsl { get; set; } = true;
        }
    }
}
