namespace OkrManagement.ViewModel.KeyResultTransaction
{
    public class AddKeyResultTransactionViewModel
    {
        public int KeyResultId { get; set; }
        public string Content { get; set; } = string.Empty;
        public int StartingRate { get; set; }
        public int EndingRate { get; set; }
        public int? UpdatedByUserId { get; set; }
    }
}
