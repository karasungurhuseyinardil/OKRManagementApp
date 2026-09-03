namespace OkrManagement.ViewModel.KeyResult
{
    public class KeyResultViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime TargetDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public decimal? Progress { get; set; }

        /// <summary>Share of the objective this key result carries.</summary>
        public int Weight { get; set; }
    }
}
