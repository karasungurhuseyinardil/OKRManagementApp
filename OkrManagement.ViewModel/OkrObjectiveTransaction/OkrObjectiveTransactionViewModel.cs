using OkrManagement.ViewModel.Objective;

namespace OkrManagement.ViewModel.OkrObjectiveTransaction
{
    public class OkrObjectiveTransactionViewModel
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string UpdatedByUserFullName { get; set; } = string.Empty;
        public DateTime UpdatedDate { get; set; }
    }
}
