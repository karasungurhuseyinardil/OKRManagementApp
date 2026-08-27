using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfOkrObjectiveUserDal : EfEntityRepositoryBase<OkrObjectiveUser, OkrManagementContext>, IOkrObjectiveUserDal
    {
        public EfOkrObjectiveUserDal(OkrManagementContext context) : base(context)
        {
        }
    }
}