using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Abstract
{
    public interface IAuthenticationService
    {
        Task<IResult> Login(UserLoginViewModel user);

        /// <summary>Whether the demo accounts are offered here and are in the database.</summary>
        Task<bool> IsDemoAvailableAsync();

        /// <summary>
        /// Signs in to one of the demo accounts, without a password. Refused
        /// unless <c>Demo:LoginEnabled</c> is set.
        /// </summary>
        Task<IResult> DemoLoginAsync(DemoLoginViewModel model);

        /// <summary>
        /// Trades a refresh token for a new pair. The one presented is spent:
        /// it is revoked and replaced, and presenting it again ends every
        /// session the user has.
        /// </summary>
        Task<IResult> RefreshAsync(string refreshToken);

        /// <summary>Ends one session by revoking its refresh token.</summary>
        Task<IResult> LogoutAsync(string refreshToken);

        /// <summary>Changes the signed-in user's password and revokes their existing tokens.</summary>
        Task<IResult> ChangePasswordAsync(ChangePasswordViewModel model);
    }
}