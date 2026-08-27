using OkrManagement.Common.Enum;
using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class CompanyObjective : BaseEntity
    {
        public string Title { get; set; } = null!; 
        public int Weight { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public int? Progress { get; set; }

        public int? StatusId { get; set; } = (int)OkrStatus.DevamEdiyor;
        public Status? Status { get; set; }

        public ICollection<CompanyObjectiveOkrObjective> CompanyObjectiveOkrObjectives { get; set; } = [];
    }
}
