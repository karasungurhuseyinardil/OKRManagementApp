namespace OkrManagement.ViewModel.User
{
    public class UpdateUserViewModel
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? EmailAddress { get; set; }
        public int? DepartmentID { get; set; }
        public int? ManagerID { get; set; }
        public bool IsActive { get; set; }
        public int RoleId { get; set; }
    }
}
