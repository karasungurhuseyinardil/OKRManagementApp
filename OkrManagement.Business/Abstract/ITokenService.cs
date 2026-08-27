using System.Security.Claims;

namespace OkrManagement.Business.Abstract
{
    public interface ITokenService
    {
        string GenerateToken(List<Claim> authClaims);
    }
}