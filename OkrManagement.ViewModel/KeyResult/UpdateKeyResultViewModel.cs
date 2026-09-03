namespace OkrManagement.ViewModel.KeyResult
{
    /// <summary>
    /// Partial update: only the fields present are applied, so a client that
    /// moves the progress slider does not have to resend the title.
    /// </summary>
    public class UpdateKeyResultViewModel
    {
        public string? Title { get; set; }
        public DateTime? TargetDate { get; set; }
        public int? Progress { get; set; }
        public int? Weight { get; set; }
    }
}
