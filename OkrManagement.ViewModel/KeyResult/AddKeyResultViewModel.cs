namespace OkrManagement.ViewModel.KeyResult
{
    public class AddKeyResultViewModel
    {
        public string Title { get; set; } = string.Empty;
        public DateTime TargetDate { get; set; }
        public int CreatedByUserId { get; set; }
        public int OkrObjectiveId { get; set; }
    }
}
