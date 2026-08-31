using System.Security.Claims;

namespace OkrManagement.Business.Abstract
{
    public interface ITokenService
    {
        string GenerateToken(List<Claim> authClaims);

        /// <summary>When a token issued right now would expire.</summary>
        DateTime AccessTokenExpiresAt { get; }
    }
}