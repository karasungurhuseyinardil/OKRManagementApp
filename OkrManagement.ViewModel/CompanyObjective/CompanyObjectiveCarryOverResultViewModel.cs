namespace OkrManagement.ViewModel.CompanyObjective
{
    /// <summary>What carrying company objectives into a new cycle did.</summary>
    public class CompanyObjectiveCarryOverResultViewModel
    {
        public int CopiedCount { get; set; }

        /// <summary>Already finished, or already in the target cycle.</summary>
        public int SkippedCount { get; set; }
    }
}
