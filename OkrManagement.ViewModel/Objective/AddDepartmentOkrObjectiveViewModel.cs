namespace OkrManagement.ViewModel.Objective
{
    public class AddDepartmentOkrObjectiveViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public int CompanyObjectiveId { get; set; }
        public int CreatedByUserId { get; set; }
    }
}
