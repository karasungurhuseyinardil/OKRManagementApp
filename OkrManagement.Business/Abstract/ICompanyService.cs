using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Company;

namespace OkrManagement.Business.Abstract
{
    public interface ICompanyService
    {
        /// <summary>An administrator gets every company; anyone else only their own.</summary>
        Task<IDataResult<List<CompanyViewModel>>> GetAllAsync();

        Task<IDataResult<CompanyViewModel>> CreateAsync(SaveCompanyViewModel model);

        Task<IResult> UpdateAsync(int id, SaveCompanyViewModel model);
    }
}
