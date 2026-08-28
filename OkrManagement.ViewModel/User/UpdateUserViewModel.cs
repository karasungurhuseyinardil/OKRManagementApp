namespace OkrManagement.ViewModel.User
{
    public class UpdateUserViewModel
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? EmailAddress { get; set; }
        public int? DepartmentID { get; set; }
        public int? ManagerID { get; set; }
        /// <summary>
        /// Nullable on purpose: this is a partial update, and a missing field
        /// used to read as false, which deactivated the account.
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>Replaces the user's roles when given; left alone when not.</summary>
        public int? RoleId { get; set; }
    }
}
