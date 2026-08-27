namespace OkrManagement.ViewModel.Objective
{
    public class AddOkrObjectiveViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public int CreatedByUserId { get; set; }
    }
}
