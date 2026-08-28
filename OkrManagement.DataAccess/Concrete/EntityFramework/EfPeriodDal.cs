using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfPeriodDal : EfEntityRepositoryBase<Period, OkrManagementContext>, IPeriodDal
    {
        private readonly OkrManagementContext _context;

        public EfPeriodDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Period?> GetCurrentAsync() =>
            await _context.Periods.FirstOrDefaultAsync(p => p.IsCurrent && p.IsActive);

        public async Task ClearCurrentExceptAsync(int periodId)
        {
            var others = await _context.Periods
                .Where(p => p.IsCurrent && p.Id != periodId)
                .ToListAsync();

            foreach (var period in others)
            {
                period.IsCurrent = false;
            }

            await _context.SaveChangesAsync();
        }
    }
}
