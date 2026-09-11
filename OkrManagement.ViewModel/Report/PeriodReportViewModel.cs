namespace OkrManagement.ViewModel.Report
{
    /// <summary>
    /// How one OKR cycle went: the totals, then the same figures per department.
    /// </summary>
    public class PeriodReportViewModel
    {
        public int PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int CompanyObjectiveCount { get; set; }
        public int CompanyAverageProgress { get; set; }

        /// <summary>Every objective in the period, cancelled ones included.</summary>
        public int ObjectiveCount { get; set; }

        /// <summary>At 100%, or marked completed short of it.</summary>
        public int CompletedObjectiveCount { get; set; }

        /// <summary>
        /// Still open and under 40% - the ones worth talking about in a review.
        /// Neither completed nor cancelled ones count.
        /// </summary>
        public int AtRiskObjectiveCount { get; set; }

        /// <summary>Given up: in <see cref="ObjectiveCount"/>, left out of every other figure.</summary>
        public int CancelledObjectiveCount { get; set; }

        /// <summary>Average progress of the objectives that were not cancelled.</summary>
        public int AverageProgress { get; set; }
        public int KeyResultCount { get; set; }

        public List<DepartmentReportRowViewModel> Departments { get; set; } = [];
    }
}
