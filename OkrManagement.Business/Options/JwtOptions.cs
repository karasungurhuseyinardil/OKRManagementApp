namespace OkrManagement.Business.Options
{
    /// <summary>
    /// Strongly typed view of the <c>JWTAuth</c> configuration section.
    /// Bound and validated once at startup so no code has to defend against
    /// missing keys at token-signing time.
    /// </summary>
    public sealed class JwtOptions
    {
        public const string SectionName = "JWTAuth";

        /// <summary>Minimum key length for HMAC-SHA256 (256 bits).</summary>
        public const int MinimumSecretKeyLength = 32;

        public string ValidIssuerUrl { get; set; } = string.Empty;

        public string ValidAudienceUrl { get; set; } = string.Empty;

        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// Access token lifetime. Short on purpose: it cannot be revoked before
        /// it expires except by the per-request security stamp check, and the
        /// refresh token is what keeps a session alive.
        /// </summary>
        public int AccessTokenMinutes { get; set; } = 60;

        /// <summary>How long a session can be kept alive without signing in again.</summary>
        public int RefreshTokenDays { get; set; } = 14;

        /// <summary>
        /// Throws with an actionable message when the section is not usable,
        /// so a misconfigured deployment fails at startup instead of handing
        /// out unsigned or unverifiable tokens later.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(SecretKey))
            {
                throw new InvalidOperationException(
                    $"{SectionName}:SecretKey is not configured. Set it with:\n" +
                    "  dotnet user-secrets set \"JWTAuth:SecretKey\" \"<at least 32 characters>\" --project OkrManagement.Api");
            }

            if (SecretKey.Length < MinimumSecretKeyLength)
            {
                throw new InvalidOperationException(
                    $"{SectionName}:SecretKey must be at least {MinimumSecretKeyLength} characters " +
                    $"for HMAC-SHA256 (currently {SecretKey.Length}).");
            }

            if (string.IsNullOrWhiteSpace(ValidIssuerUrl) || string.IsNullOrWhiteSpace(ValidAudienceUrl))
            {
                throw new InvalidOperationException(
                    $"{SectionName}:ValidIssuerURL and {SectionName}:ValidAudienceURL must both be configured.");
            }

            if (AccessTokenMinutes <= 0)
            {
                throw new InvalidOperationException($"{SectionName}:AccessTokenMinutes must be a positive number of minutes.");
            }

            if (RefreshTokenDays <= 0)
            {
                throw new InvalidOperationException($"{SectionName}:RefreshTokenDays must be a positive number of days.");
            }
        }
    }
}
