namespace OkrManagement.ViewModel.Objective
{
    /// <summary>What a carry-over actually did, so the client can say so.</summary>
    public class CarryOverResultViewModel
    {
        public int CopiedObjectiveCount { get; set; }
        public int CopiedKeyResultCount { get; set; }

        /// <summary>
        /// Objectives left behind: already finished, or already carried over by an
        /// earlier run.
        /// </summary>
        public int SkippedObjectiveCount { get; set; }

        /// <summary>
        /// Copies that found their company objective in the target cycle and are
        /// linked to it. A department objective that lands unlinked rolls up to
        /// nothing, so this is worth reporting.
        /// </summary>
        public int LinkedToCompanyObjectiveCount { get; set; }
    }
}
