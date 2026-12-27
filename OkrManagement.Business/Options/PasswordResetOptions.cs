namespace OkrManagement.Business.Options
{
    /// <summary>The <c>PasswordReset</c> configuration section.</summary>
    public sealed class PasswordResetOptions
    {
        public const string SectionName = "PasswordReset";

        /// <summary>
        /// The web page that takes the token, e.g.
        /// <c>https://okrmanagementsystem.onrender.com/reset-password</c>. The link in the
        /// e-mail is this with <c>?token=...</c> appended. Without it no e-mail
        /// can point anywhere, so none is sent.
        /// </summary>
        public string ResetUrl { get; set; } = string.Empty;

        /// <summary>How long a link works. Short: whoever holds it can set the password.</summary>
        public int TokenMinutes { get; set; } = 30;

        /// <summary>
        /// A second request for the same account within this many seconds sends
        /// nothing, so the form cannot be used to flood someone's inbox.
        /// </summary>
        public int ResendCooldownSeconds { get; set; } = 60;

        /// <summary>
        /// How long the link in an invitation works. Longer than a reset link:
        /// a new colleague may not open their mail the same hour.
        /// </summary>
        public int InviteTokenHours { get; set; } = 72;

        /// <summary>
        /// The most links - invitations and reset e-mails together - issued in any
        /// 24 hours before queued invitations wait. Below the mail provider's own
        /// daily cap (Brevo's free plan: 300), leaving room for reset e-mails.
        /// </summary>
        public int MailsPerDay { get; set; } = 250;
    }
}
