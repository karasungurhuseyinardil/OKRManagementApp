namespace OkrManagement.ViewModel.KeyResult
{
    public class AddKeyResultViewModel
    {
        public string Title { get; set; } = string.Empty;
        public DateTime TargetDate { get; set; }
        public int CreatedByUserId { get; set; }
        public int OkrObjectiveId { get; set; }

        /// <summary>Left out, the key result counts the same as its siblings.</summary>
        public int? Weight { get; set; }
    }
}
