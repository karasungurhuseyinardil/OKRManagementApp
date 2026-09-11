namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Progress flows upward: key results decide their objective's progress, and
    /// department objectives decide the progress of the company objectives they
    /// are linked to. A level with nothing beneath it keeps whatever was entered
    /// by hand.
    /// </summary>
    public interface IProgressRollupService
    {
        /// <summary>
        /// Recomputes one objective from its key results, then the company
        /// objectives it feeds. Safe to call when nothing changed.
        /// </summary>
        Task RecalculateForObjectiveAsync(int okrObjectiveId);

        /// <summary>Recomputes one company objective from the objectives linked to it.</summary>
        Task RecalculateForCompanyObjectiveAsync(int companyObjectiveId);

        /// <summary>
        /// Recomputes every derived figure outside closed periods: objectives from
        /// their key results first, then company objectives from those. Brings back
        /// in line rows whose progress was typed in rather than derived - seed data,
        /// or anything written before the rollup existed. Also closes links whose
        /// objective or company objective was deleted. Returns how many rows it
        /// corrected; running it again corrects none.
        /// </summary>
        Task<int> RecalculateAllAsync();

        /// <summary>
        /// True when the objective has key results, meaning its progress is
        /// derived and a value sent by a client would only be overwritten.
        /// </summary>
        Task<bool> ObjectiveProgressIsDerivedAsync(int okrObjectiveId);

        /// <summary>True when the company objective has objectives linked to it.</summary>
        Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId);
    }
}
