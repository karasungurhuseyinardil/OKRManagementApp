using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.CompanyObjective;

namespace OkrManagement.DataAccess.Abstract
{
    public interface ICompanyObjectiveDal : IEntityRepository<CompanyObjective>
    {
        Task<CompanyObjectiveDetailViewModel?> GetCompanyObjectiveWithOkrObjectivesAsync(int companyObjectiveId);
    }
}