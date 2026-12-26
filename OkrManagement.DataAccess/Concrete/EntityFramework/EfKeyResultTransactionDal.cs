using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfKeyResultTransactionDal : EfEntityRepositoryBase<KeyResultTransaction, OkrManagementContext>, IKeyResultTransactionDal
    {
        private readonly OkrManagementContext _context;

        public EfKeyResultTransactionDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<KeyResultTransactionViewModel>> GetByKeyResultIdAsync(int keyResultId)
        {
            return await _context.KeyResultTransactions
                .AsNoTracking()
                .Where(t => t.KeyResultId == keyResultId && t.IsActive)
                .OrderByDescending(t => t.UpdatedDate)
                .Select(t => new KeyResultTransactionViewModel
                {
                    Id = t.Id,
                    KeyResultId = t.KeyResultId,
                    Content = t.Content,
                    StartingRate = t.StartingRate,
                    EndingRate = t.EndingRate,
                    Value = t.Value,
                    UpdatedByUserFullName = t.UpdatedByUser == null
                        ? string.Empty
                        : t.UpdatedByUser.FirstName + " " + t.UpdatedByUser.LastName,
                    UpdatedDate = t.UpdatedDate
                })
                .ToListAsync();
        }
    }
}
