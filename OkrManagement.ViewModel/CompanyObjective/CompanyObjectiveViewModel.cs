using OkrManagement.ViewModel.Objective;

namespace OkrManagement.ViewModel.CompanyObjective
{
    public class CompanyObjectiveViewModel
    {

        /// <summary>The OKR cycle this objective belongs to.</summary>
        public int? PeriodId { get; set; }
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public decimal? Progress { get; set; }
        public int TotalWeight { get; set; }
        public int StatusId { get; set; }

    }
}
