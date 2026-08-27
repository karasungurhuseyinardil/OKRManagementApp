namespace OkrManagement.ViewModel.User
{
    public class ManagerViewModel
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = [];
    }
}
