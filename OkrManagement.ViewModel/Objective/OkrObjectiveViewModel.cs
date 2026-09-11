using OkrManagement.ViewModel.KeyResult;

namespace OkrManagement.ViewModel.Objective
{
    public class OkrObjectiveViewModel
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
        public int? StatusId { get; set; }
        public string? CreatedByUserName { get; set; }

        /// <summary>
        /// The company objective a department objective counts towards. Null for
        /// a personal objective, and for a department objective whose link was
        /// lost - a carried copy that found no counterpart, for one.
        /// </summary>
        public int? CompanyObjectiveId { get; set; }
        public string? CompanyObjectiveTitle { get; set; }

        public List<KeyResultViewModel> KeyResults { get; set; } = [];
    }
}
