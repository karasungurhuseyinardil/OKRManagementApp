using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IRefreshTokenDal : IEntityRepository<RefreshToken>
    {
        Task<RefreshToken?> GetByHashAsync(string tokenHash);

        /// <summary>
        /// Ends every live session for one user. Used when a token that was
        /// already spent is presented again, which means one of the two holders
        /// is not its owner.
        /// </summary>
        Task RevokeAllForUserAsync(int userId);
    }
}
