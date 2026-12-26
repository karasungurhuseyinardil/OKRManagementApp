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

        /// <summary>
        /// True while someone holds this key result through an accepted
        /// suggestion: its progress comes from their objectives.
        /// </summary>
        public bool IsProgressDerived { get; set; }

        /// <summary>Null, as the other values are, when it is tracked as a percentage.</summary>
        public decimal? TargetValue { get; set; }
        public decimal? StartValue { get; set; }
        public decimal? CurrentValue { get; set; }
        public string? Unit { get; set; }
    }
}
