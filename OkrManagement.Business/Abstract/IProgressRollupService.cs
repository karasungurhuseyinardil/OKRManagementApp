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
        /// True when the objective has key results, meaning its progress is
        /// derived and a value sent by a client would only be overwritten.
        /// </summary>
        Task<bool> ObjectiveProgressIsDerivedAsync(int okrObjectiveId);

        /// <summary>True when the company objective has objectives linked to it.</summary>
        Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId);
    }
}
