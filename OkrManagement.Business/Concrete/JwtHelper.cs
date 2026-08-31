using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Options;

namespace OkrManagement.Business.Concrete
{
    public class JwtHelper : ITokenService
    {
        private readonly JwtOptions _options;

        public JwtHelper(JwtOptions options)
        {
            _options = options;
        }

        public DateTime AccessTokenExpiresAt => DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

        public string GenerateToken(List<Claim> authClaims)
        {
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

            var token = new JwtSecurityToken(
                issuer: _options.ValidIssuerUrl,
                audience: _options.ValidAudienceUrl,
                expires: AccessTokenExpiresAt,
                claims: authClaims,
                signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
