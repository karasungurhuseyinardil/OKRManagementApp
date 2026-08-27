using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfKeyResult : EfEntityRepositoryBase<KeyResult, OkrManagementContext>, IKeyResultDal
    {
        public EfKeyResult(OkrManagementContext context) : base(context)
        {
        }
    }
}