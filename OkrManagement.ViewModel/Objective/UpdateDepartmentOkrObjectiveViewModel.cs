namespace OkrManagement.ViewModel.Objective
{
    public class UpdateDepartmentOkrObjectiveViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public int StatusId { get; set; }
        public int CompanyObjectiveId { get; set; }
    }
}
