using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Abstract;

namespace OkrManagement.Business.Extensions
{
    /// <summary>
    /// One question asked from several managers: may this record still be
    /// written to, or has the cycle it belongs to been closed?
    /// </summary>
    public static class PeriodGuardExtensions
    {
        /// <summary>True when the objective belongs to a closed cycle.</summary>
        public static async Task<bool> IsObjectiveInClosedPeriodAsync(
            this IPeriodService periodService, IOkrObjectiveDal objectiveDal, int objectiveId)
        {
            var objective = await objectiveDal.GetAsync(o => o.Id == objectiveId);

            return objective is not null && await periodService.IsPeriodClosedAsync(objective.PeriodId);
        }
    }
}
