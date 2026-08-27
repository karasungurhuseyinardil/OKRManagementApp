using System.Security.Claims;

namespace OkrManagement.Core.Extensions
{
    public static class ClaimExtensions
    {
        public static int GetUserId(this ClaimsPrincipal? user)
        {
            var idClaim = user?.FindFirst(ClaimTypes.NameIdentifier);
            if (idClaim != null && int.TryParse(idClaim.Value, out int userId))
            {
                return userId;
            }
            return 0;
        }
    }
}
