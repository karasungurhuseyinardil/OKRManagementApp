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
    }
}
