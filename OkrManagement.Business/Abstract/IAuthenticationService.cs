using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Abstract
{
    public interface IAuthenticationService
    {
        Task<IResult> Login(UserLoginViewModel user);
    }
}