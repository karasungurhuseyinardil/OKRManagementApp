using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfKeyResultOkrObjectiveDal : EfEntityRepositoryBase<KeyResultOkrObjective, OkrManagementContext>, IKeyResultOkrObjectiveDal
    {
        public EfKeyResultOkrObjectiveDal(OkrManagementContext context) : base(context)
        {
        }
    }
}
