namespace OkrManagement.ViewModel.Objective
{
    public class AddOkrObjectiveViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public int CreatedByUserId { get; set; }

        /// <summary>
        /// Cycle to file this objective under. Left out, it lands in the
        /// current period.
        /// </summary>
        public int? PeriodId { get; set; }
    }
}
