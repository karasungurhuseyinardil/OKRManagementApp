using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.Abstract
{
    /// <summary>Opening many accounts at once from an Excel list.</summary>
    public interface IUserImportService
    {
        /// <summary>
        /// An empty list to fill in, with the company's departments and the
        /// roles offered as drop-downs.
        /// </summary>
        Task<IDataResult<byte[]>> BuildTemplateAsync();

        /// <summary>
        /// Checks every row and, unless <paramref name="dryRun"/> is set and when
        /// no row has a problem, creates them all in one go. One bad row stops
        /// the whole file, so a list is never half imported.
        /// </summary>
        Task<IDataResult<UserImportResultViewModel>> ImportAsync(Stream file, bool dryRun);
    }
}
