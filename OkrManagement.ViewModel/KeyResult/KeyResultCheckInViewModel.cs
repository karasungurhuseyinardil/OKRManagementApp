namespace OkrManagement.ViewModel.KeyResult
{
    /// <summary>Where a key result stands now, and optionally why.</summary>
    public class KeyResultCheckInViewModel
    {
        /// <summary>Nullable so that leaving it out is refused instead of read as 0.</summary>
        public int? Progress { get; set; }

        /// <summary>Left empty, the history says from what to what it moved.</summary>
        public string? Note { get; set; }
    }
}
