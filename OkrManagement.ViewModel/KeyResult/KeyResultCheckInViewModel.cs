namespace OkrManagement.ViewModel.KeyResult
{
    /// <summary>Where a key result stands now, and optionally why.</summary>
    public class KeyResultCheckInViewModel
    {
        /// <summary>For a key result tracked as a percentage.</summary>
        public int? Progress { get; set; }

        /// <summary>For a measured key result: the figure now. Progress follows from it.</summary>
        public decimal? Value { get; set; }

        /// <summary>Left empty, the history says from what to what it moved.</summary>
        public string? Note { get; set; }
    }
}
