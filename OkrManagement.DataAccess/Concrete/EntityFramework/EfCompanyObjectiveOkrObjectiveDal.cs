using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfCompanyObjectiveOkrObjectiveDal : EfEntityRepositoryBase<CompanyObjectiveOkrObjective, OkrManagementContext>, ICompanyObjectiveOkrObjectiveDal
    {
        public EfCompanyObjectiveOkrObjectiveDal(OkrManagementContext context) : base(context)
        {
        }
    }
}