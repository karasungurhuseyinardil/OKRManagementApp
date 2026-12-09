using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IPasswordResetTokenDal : IEntityRepository<PasswordResetToken>
    {
        Task<PasswordResetToken?> GetByHashAsync(string tokenHash);

        /// <summary>When the user's newest link was issued, or null if they never asked for one.</summary>
        Task<DateTime?> GetLatestIssueDateAsync(int userId);

        /// <summary>Spends every link the user still holds, so only the newest one works.</summary>
        Task InvalidateAllForUserAsync(int userId);

        /// <summary>How many links were issued since <paramref name="since"/>, in every company: each one was an e-mail.</summary>
        Task<int> CountIssuedSinceAsync(DateTime since);

        /// <summary>The oldest link issued since <paramref name="since"/>, or null if none was.</summary>
        Task<DateTime?> GetOldestIssueDateSinceAsync(DateTime since);
    }
}
