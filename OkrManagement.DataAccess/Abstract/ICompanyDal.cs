using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Company;

namespace OkrManagement.DataAccess.Abstract
{
    public interface ICompanyDal : IEntityRepository<Company>
    {
        /// <summary>Every company the caller can see, with head counts, by name.</summary>
        Task<List<CompanyViewModel>> GetListAsync();
    }
}
