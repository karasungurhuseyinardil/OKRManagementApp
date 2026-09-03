namespace OkrManagement.ViewModel.Authentication
{
    /// <summary>What a successful sign-in or refresh hands back.</summary>
    public class AuthTokensViewModel
    {
        public string Token { get; set; } = string.Empty;

        /// <summary>Spent once: refreshing rotates it for a new one.</summary>
        public string RefreshToken { get; set; } = string.Empty;

        public DateTime AccessTokenExpiresAt { get; set; }

        /// <summary>
        /// The account is on a password an administrator set. The client should
        /// send the user to change it; the API refuses everything else anyway.
        /// </summary>
        public bool MustChangePassword { get; set; }
    }
}
