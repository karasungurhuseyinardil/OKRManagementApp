using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfRefreshTokenDal : EfEntityRepositoryBase<RefreshToken, OkrManagementContext>, IRefreshTokenDal
    {
        private readonly OkrManagementContext _context;

        public EfRefreshTokenDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<RefreshToken?> GetByHashAsync(string tokenHash) =>
            await _context.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash);

        public async Task RevokeAllForUserAsync(int userId)
        {
            var live = await _context.RefreshTokens
                .Where(r => r.UserId == userId && r.RevokedDate == null)
                .ToListAsync();

            foreach (var token in live)
            {
                token.RevokedDate = DateTime.UtcNow;
            }

            if (live.Count > 0)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}
