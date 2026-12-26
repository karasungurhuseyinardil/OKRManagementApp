namespace OkrManagement.ViewModel.KeyResultTransaction
{
    /// <summary>One entry in a key result's progress history.</summary>
    public class KeyResultTransactionViewModel
    {
        public int Id { get; set; }
        public int KeyResultId { get; set; }
        public string Content { get; set; } = string.Empty;
        public int StartingRate { get; set; }
        public int EndingRate { get; set; }

        /// <summary>The measured value checked in; null on a percentage key result.</summary>
        public decimal? Value { get; set; }
        public string UpdatedByUserFullName { get; set; } = string.Empty;
        public DateTime UpdatedDate { get; set; }
    }
}
