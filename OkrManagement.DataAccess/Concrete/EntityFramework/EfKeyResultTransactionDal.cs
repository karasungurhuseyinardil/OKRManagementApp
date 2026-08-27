using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfKeyResultTransactionDal : EfEntityRepositoryBase<KeyResultTransaction, OkrManagementContext>, IKeyResultTransactionDal
    {
        public EfKeyResultTransactionDal(OkrManagementContext context) : base(context)
        {
        }
    }
}
