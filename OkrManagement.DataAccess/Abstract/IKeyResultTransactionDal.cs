using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IKeyResultTransactionDal : IEntityRepository<KeyResultTransaction>
    {
        /// <summary>Progress history for one key result, newest first.</summary>
        Task<List<KeyResultTransactionViewModel>> GetByKeyResultIdAsync(int keyResultId);
    }
}
