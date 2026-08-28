using OkrManagement.ViewModel.Report;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IReportDal
    {
        /// <summary>
        /// Everything one period report needs, or null when the period does not
        /// exist. Objectives with no department fall under an "unassigned" row
        /// rather than being dropped.
        /// </summary>
        Task<PeriodReportViewModel?> GetPeriodReportAsync(int periodId);
    }
}
