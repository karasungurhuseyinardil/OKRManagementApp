namespace OkrManagement.ViewModel.User
{
    public class CreateUserViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int? DepartmentID { get; set; }
        public int? ManagerID { get; set; }
        public int RoleId { get; set; } = 3; // Default to User role
    }
}
