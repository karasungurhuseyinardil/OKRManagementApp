using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfOkrObjectiveTransactionDal : EfEntityRepositoryBase<OkrObjectiveTransaction, OkrManagementContext>, IOkrObjectiveTransactionDal
    {
        public EfOkrObjectiveTransactionDal(OkrManagementContext context) : base(context)
        {
        }
    }
}
