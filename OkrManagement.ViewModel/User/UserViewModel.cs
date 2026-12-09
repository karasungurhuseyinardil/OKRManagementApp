namespace OkrManagement.ViewModel.User
{
    public class UserViewModel
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? ManagerId { get; set; }
        public string ManagerName { get; set; } = string.Empty;
        public DateTime? StartWorkDate { get; set; }
        public string EmailAddress { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<string> Role {  get; set; } = [];

        /// <summary>pending, sent or failed; null for someone never invited.</summary>
        public string? InviteStatus { get; set; }
        public DateTime? InviteSentDate { get; set; }
    }
}
