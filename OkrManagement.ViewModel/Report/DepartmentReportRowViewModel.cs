namespace OkrManagement.ViewModel.Report
{
    /// <summary>One department's line in a period report.</summary>
    public class DepartmentReportRowViewModel
    {
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int UserCount { get; set; }
        public int ObjectiveCount { get; set; }
        public int CompletedObjectiveCount { get; set; }
        public int AtRiskObjectiveCount { get; set; }

        /// <summary>Given up: in the objective count, left out of the other figures.</summary>
        public int CancelledObjectiveCount { get; set; }

        public int AverageProgress { get; set; }
    }
}
