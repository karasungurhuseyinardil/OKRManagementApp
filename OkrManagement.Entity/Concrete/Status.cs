using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class Status : BaseEntity
    {
        public string StatusName { get; set; } = null!;

        public ICollection<CompanyObjective> CompanyObjectives { get; set; } = [];
    }
}
