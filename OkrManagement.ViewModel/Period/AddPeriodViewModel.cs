namespace OkrManagement.ViewModel.Period
{
    public class AddPeriodViewModel
    {
        public string Name { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>Makes this the current period, moving the flag off the previous one.</summary>
        public bool IsCurrent { get; set; }
    }
}
