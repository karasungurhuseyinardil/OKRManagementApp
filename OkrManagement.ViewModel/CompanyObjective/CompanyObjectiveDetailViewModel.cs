using OkrManagement.ViewModel.Objective;

namespace OkrManagement.ViewModel.CompanyObjective
{
    public class CompanyObjectiveDetailViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public DateTime CreatedDate { get; set; }
        public decimal? Progress { get; set; }
        public int? StatusId { get; set; }
        public List<OkrObjectiveViewModel> OkrObjectives { get; set; } = [];
    }
}
