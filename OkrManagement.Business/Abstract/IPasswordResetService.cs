using OkrManagement.Core.Utilities.Results;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Abstract
{
    /// <summary>"Forgot my password": a single-use link by e-mail, then a new password.</summary>
    public interface IPasswordResetService
    {
        /// <summary>
        /// E-mails a reset link when the address belongs to an active account.
        /// Answers the same either way, so the endpoint cannot be used to learn
        /// which addresses are registered.
        /// </summary>
        Task<IResult> RequestAsync(ForgotPasswordViewModel model);

        /// <summary>Spends a link from the e-mail and sets the new password.</summary>
        Task<IResult> ResetAsync(ResetPasswordViewModel model);

        /// <summary>
        /// Mails a newly created user a link to choose their first password.
        /// False when it could not be sent; the user can still ask for a reset.
        /// </summary>
        Task<bool> SendInviteAsync(User user);
    }
}
