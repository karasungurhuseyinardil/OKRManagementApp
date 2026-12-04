using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Dashboard;

namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// The figures behind the dashboards. Computed here once, so the web and the
    /// mobile app show the same numbers, and the caller's rights decide which
    /// objectives a scope may read.
    /// </summary>
    public interface IDashboardService
    {
        Task<IDataResult<DashboardSummaryViewModel>> GetSummaryAsync(DashboardQuery query);

        Task<IDataResult<DashboardTrendViewModel>> GetTrendAsync(DashboardQuery query);

        /// <summary>The scope split by <paramref name="by"/>: <c>department</c> or <c>user</c>.</summary>
        Task<IDataResult<DashboardBreakdownViewModel>> GetBreakdownAsync(DashboardQuery query, string by);

        /// <summary>Key results that are behind, and key results that are due.</summary>
        Task<IDataResult<DashboardAttentionViewModel>> GetAttentionAsync(DashboardQuery query);

        /// <summary>Company objectives and what feeds them, as far as the caller may see.</summary>
        Task<IDataResult<DashboardAlignmentViewModel>> GetAlignmentAsync(int? periodId);
    }
}
