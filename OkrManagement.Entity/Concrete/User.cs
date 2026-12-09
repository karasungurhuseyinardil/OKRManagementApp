using OkrManagement.Core.Entities.Concrete;


namespace OkrManagement.Entity.Concrete
{
    public class User : BaseEntity, ICompanyOwned
    {
        /// <summary>The company this row belongs to.</summary>
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;

        /// <summary>
        /// Rotated whenever tokens must stop working - a password change, a
        /// deactivation, a role change. Issued into the token and compared
        /// against this value on every request.
        /// </summary>
        public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Set when an administrator resets the password. The account works only
        /// far enough to choose a new one until it is cleared.
        /// </summary>
        public bool MustChangePassword { get; set; }
        public DateTime? StartWorkDate { get; set; }
        public int? DepartmentID { get; set; }
        public int? ManagerID { get; set; }
        public string EmailAddress { get; set; } = null!;

        /// <summary>
        /// Name and e-mail folded for searching - see SearchNormalizer. Kept as
        /// a column because SQLite cannot fold Turkish letters in a query.
        /// </summary>
        public string NormalizedSearch { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }

        public ICollection<UserRole> UserRoles { get; set; } = [];
        public Department? Departments { get; set; }
        public User? Manager { get; set; }
        public ICollection<OkrObjectiveUser> OkrObjectiveUsers { get; set; } = [];
    }
}

