using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfPasswordResetTokenDal : EfEntityRepositoryBase<PasswordResetToken, OkrManagementContext>, IPasswordResetTokenDal
    {
        private readonly OkrManagementContext _context;

        public EfPasswordResetTokenDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<PasswordResetToken?> GetByHashAsync(string tokenHash) =>
            await _context.PasswordResetTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

        public async Task<DateTime?> GetLatestIssueDateAsync(int userId) =>
            await _context.PasswordResetTokens
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedDate)
                .Select(t => (DateTime?)t.CreatedDate)
                .FirstOrDefaultAsync();

        public async Task<int> CountIssuedSinceAsync(DateTime since) =>
            await _context.PasswordResetTokens.CountAsync(t => t.CreatedDate >= since);

        public async Task<DateTime?> GetOldestIssueDateSinceAsync(DateTime since) =>
            await _context.PasswordResetTokens
                .Where(t => t.CreatedDate >= since)
                .OrderBy(t => t.CreatedDate)
                .Select(t => (DateTime?)t.CreatedDate)
                .FirstOrDefaultAsync();

        public async Task InvalidateAllForUserAsync(int userId)
        {
            var live = await _context.PasswordResetTokens
                .Where(t => t.UserId == userId && t.UsedDate == null)
                .ToListAsync();

            foreach (var token in live)
            {
                token.UsedDate = DateTime.UtcNow;
            }

            if (live.Count > 0)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}
