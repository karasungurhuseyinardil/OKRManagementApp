using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Business.Abstract
{
    public interface ICompanyObjectiveService
    {
        Task<IResult> CreateCompanyObjectiveAsync(AddCompanyObjectiveViewModel companyObjectiveViewModel);

        /// <summary>Company objectives, optionally narrowed to one period.</summary>
        Task<IDataResult<List<CompanyObjectiveViewModel>>> GetAllCompanyObjectivesAsync(int? periodId = null);

        Task<IResult> DeleteCompanyObjectiveAsync(int id);

        /// <summary>
        /// Copies unfinished company objectives into another cycle. Department
        /// objectives carried afterwards reattach to them by title.
        /// </summary>
        Task<IDataResult<CompanyObjectiveCarryOverResultViewModel>> CarryOverAsync(CarryOverObjectivesViewModel model);

        Task<IResult> UpdateCompanyObjectiveAsync(UpdateCompanyObjectiveViewModel companyObjectiveViewModel, int id);

        Task<IDataResult<CompanyObjectiveDetailViewModel>> GetCompanyObjectiveWithOkrObjectivesAsync(int companyObjectiveId);
    }
}