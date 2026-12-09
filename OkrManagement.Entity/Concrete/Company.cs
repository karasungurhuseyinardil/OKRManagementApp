using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// An organisation using the system. Users, departments and objectives each
    /// belong to one, and nobody outside the platform administrators sees past
    /// their own.
    /// </summary>
    public class Company : BaseEntity
    {
        /// <summary>The company every row written before companies existed belongs to.</summary>
        public const int DefaultCompanyId = 1;

        public string Name { get; set; } = null!;

        /// <summary>Name folded for searching - see SearchNormalizer.</summary>
        public string NormalizedName { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }

        public DateTime UpdatedDate { get; set; }
    }
}
