using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IOkrObjectiveTransactionDal : IEntityRepository<OkrObjectiveTransaction>
    {
    }
}
