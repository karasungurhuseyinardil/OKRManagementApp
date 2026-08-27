using OkrManagement.Core.Entities.Concrete;


namespace OkrManagement.Entity.Concrete
{
    public class Role : BaseEntity
    {
        public string Name { get; set; } = null!;
        public string? Permissions { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }

        public ICollection<UserRole> UserRoles { get; set; } = [];
    }
}

