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

        public decimal? StartValue { get; set; }
        public decimal? TargetValue { get; set; }

        /// <summary>Sent empty, the unit is removed.</summary>
        public string? Unit { get; set; }

        /// <summary>
        /// False turns a measured key result back into a plain percentage, at the
        /// progress it had. Needed because an absent value means "unchanged".
        /// </summary>
        public bool? IsMeasured { get; set; }
    }
}
