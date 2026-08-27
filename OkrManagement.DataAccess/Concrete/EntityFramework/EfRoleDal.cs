using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfRoleDal : EfEntityRepositoryBase<Role, OkrManagementContext>, IRoleDal
    {
        public EfRoleDal(OkrManagementContext context) : base(context)
        {
        }
    }
}