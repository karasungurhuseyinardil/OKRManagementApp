using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class CompanyObjectiveOkrObjective : BaseEntity
    {
        public int CompanyObjectiveId { get; set; }
        public CompanyObjective CompanyObjective { get; set; } = null!;

        public int ObjectiveId { get; set; }
        public OkrObjective Objective { get; set; } = null!;
    }
}
