using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Abstract
{
    public interface IAuthenticationService
    {
        Task<IResult> Login(UserLoginViewModel user);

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