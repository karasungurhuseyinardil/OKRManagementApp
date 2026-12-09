using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class Department : BaseEntity, ICompanyOwned
    {
        /// <summary>The company this row belongs to.</summary>
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string Name { get; set; } = null!;

        /// <summary>Name folded for searching - see SearchNormalizer.</summary>
        public string NormalizedName { get; set; } = string.Empty;
        public int? DepartmentManagerID { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }

        public ICollection<User> Users { get; set; } = [];
    }
}
