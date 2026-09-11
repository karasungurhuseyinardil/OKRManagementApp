namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Progress flows upward: key results decide their objective's progress,
    /// department objectives decide the progress of the company objectives they
    /// are linked to, and the objectives of people who accepted a key result
    /// decide that key result's progress. A level with nothing beneath it keeps
    /// whatever was entered by hand. A cancelled objective keeps its own figure
    /// but counts towards nothing above it.
    /// </summary>
    public interface IProgressRollupService
    {
        /// <summary>
        /// Recomputes one objective from its key results, then what it feeds: the
        /// company objectives it is linked to, and the key results it was assigned
        /// from - and upward from those. Safe to call when nothing changed.
        /// </summary>
        Task RecalculateForObjectiveAsync(int okrObjectiveId);

        /// <summary>
        /// Recomputes an assigned key result from the objectives of the people who
        /// took it on, then everything above it. A key result nobody holds is left
        /// as it is.
        /// </summary>
        Task RecalculateForKeyResultAsync(int keyResultId);

        /// <summary>
        /// True while someone holds the key result through an accepted suggestion:
        /// its progress comes from their objectives, and a value sent by a client
        /// would only be overwritten.
        /// </summary>
        Task<bool> KeyResultProgressIsDerivedAsync(int keyResultId);

        /// <summary>Recomputes one company objective from the objectives linked to it.</summary>
        Task RecalculateForCompanyObjectiveAsync(int companyObjectiveId);

        /// <summary>
        /// Recomputes every derived figure outside closed periods: objectives from
        /// their key results first, then company objectives from those. Brings back
        /// in line rows whose progress was typed in rather than derived - seed data,
        /// or anything written before the rollup existed. Assigned key results are
        /// worked out level by level along the chain. Also closes links and
        /// assignments with a deleted end. Returns how many rows it corrected;
        /// running it again corrects none.
        /// </summary>
        Task<int> RecalculateAllAsync();

        /// <summary>
        /// True when the objective has key results, meaning its progress is
        /// derived and a value sent by a client would only be overwritten.
        /// </summary>
        Task<bool> ObjectiveProgressIsDerivedAsync(int okrObjectiveId);

        /// <summary>
        /// True when the company objective has a linked objective that counts -
        /// active and not cancelled.
        /// </summary>
        Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId);

        /// <summary>
        /// Which of these company objectives have a derived progress, in one query
        /// for a whole list. Same rule as <see cref="CompanyObjectiveProgressIsDerivedAsync"/>.
        /// </summary>
        Task<IReadOnlySet<int>> CompanyObjectivesWithDerivedProgressAsync(IReadOnlyCollection<int> companyObjectiveIds);
    }
}
