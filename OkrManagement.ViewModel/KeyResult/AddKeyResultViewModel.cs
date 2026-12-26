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

        /// <summary>
        /// Set to measure the key result in its own unit; left out, it is
        /// tracked as a percentage.
        /// </summary>
        public decimal? TargetValue { get; set; }

        /// <summary>Where the measure stands today. Left out, zero.</summary>
        public decimal? StartValue { get; set; }

        public string? Unit { get; set; }
    }
}
