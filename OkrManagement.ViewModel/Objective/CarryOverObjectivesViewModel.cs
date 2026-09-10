namespace OkrManagement.ViewModel.Objective
{
    /// <summary>Which cycle to copy unfinished objectives from, and into.</summary>
    public class CarryOverObjectivesViewModel
    {
        public int FromPeriodId { get; set; }
        public int ToPeriodId { get; set; }
    }
}
