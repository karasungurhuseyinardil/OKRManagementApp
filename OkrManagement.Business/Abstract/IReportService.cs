using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Report;

namespace OkrManagement.Business.Abstract
{
    public interface IReportService
    {
        /// <summary>How one period went, in totals and per department.</summary>
        Task<IDataResult<PeriodReportViewModel>> GetPeriodReportAsync(int periodId);

        /// <summary>
        /// The same report as a CSV file, for the spreadsheet it will end up in
        /// anyway.
        /// </summary>
        Task<IDataResult<(string FileName, byte[] Content)>> ExportPeriodReportAsync(int periodId);
    }
}
