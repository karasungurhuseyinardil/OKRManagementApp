namespace OkrManagement.ViewModel.OkrObjectiveTransaction
{
    public class AddOkrObjectiveTransactionViewModel
    {
        public int OkrObjectiveId { get; set; }
        public string Content { get; set; } = string.Empty;
        public int UpdatedByUserId { get; set; }
        public int StatusId { get; set; }
    }
}
