using OkrManagement.Core.Entities.Concrete;


namespace OkrManagement.Entity.Concrete
{
    public class User : BaseEntity
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;

        /// <summary>
        /// Rotated whenever tokens must stop working - a password change, a
        /// deactivation, a role change. Issued into the token and compared
        /// against this value on every request.
        /// </summary>
        public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime? StartWorkDate { get; set; }
        public int? DepartmentID { get; set; }
        public int? ManagerID { get; set; }
        public string EmailAddress { get; set; } = null!;
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }

        public ICollection<UserRole> UserRoles { get; set; } = [];
        public Department? Departments { get; set; }
        public User? Manager { get; set; }
        public ICollection<OkrObjectiveUser> OkrObjectiveUsers { get; set; } = [];
    }
}

