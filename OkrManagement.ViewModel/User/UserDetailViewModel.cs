namespace OkrManagement.ViewModel.User
{
    public class UserDetailViewModel
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public int? ManagerId { get; set; }
        public string ManagerName { get; set; } = string.Empty;
        public string? ManagerDepartmentName { get; set; }
        public DateTime? StartWorkDate { get; set; }
        public string EmailAddress { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<string> Role { get; set; } = [];
        public List<ManagerViewModel> Colleagues { get; set; } = [];
    }
}
