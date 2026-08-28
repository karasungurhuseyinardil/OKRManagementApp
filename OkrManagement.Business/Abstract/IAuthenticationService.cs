using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Abstract
{
    public interface IAuthenticationService
    {
        Task<IResult> Login(UserLoginViewModel user);

        /// <summary>Changes the signed-in user's password and revokes their existing tokens.</summary>
        Task<IResult> ChangePasswordAsync(ChangePasswordViewModel model);
    }
}