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

        public int ObjectiveCount { get; set; }
        public int CompletedObjectiveCount { get; set; }

        /// <summary>Objectives under 40% - the ones worth talking about in a review.</summary>
        public int AtRiskObjectiveCount { get; set; }

        public int AverageProgress { get; set; }
        public int KeyResultCount { get; set; }

        public List<DepartmentReportRowViewModel> Departments { get; set; } = [];
    }
}
