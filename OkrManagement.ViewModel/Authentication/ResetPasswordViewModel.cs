namespace OkrManagement.ViewModel.Authentication
{
    /// <summary>The token from the e-mailed link, and the password the user chose.</summary>
    public class ResetPasswordViewModel
    {
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}
