namespace OkrManagement.ViewModel.CompanyObjective
{
    public class AddCompanyObjectiveViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }

        /// <summary>
        /// Cycle to file this objective under. Left out, it lands in the
        /// current period.
        /// </summary>
        public int? PeriodId { get; set; }
    }
}
