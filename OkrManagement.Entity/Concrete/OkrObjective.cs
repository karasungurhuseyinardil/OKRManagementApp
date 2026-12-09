using OkrManagement.Common.Enum;
using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class OkrObjective : BaseEntity, ICompanyOwned
    {
        /// <summary>The company this row belongs to.</summary>
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string Title { get; set; } = null!;
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public int Weight { get; set; }
        public int? Progress { get; set; }
        public int? StatusId { get; set; } = (int)OkrStatus.DevamEdiyor;
        public Status? Status { get; set; }

        /// <summary>
        /// The OKR cycle this objective belongs to. Null only for rows that
        /// predate periods and were never assigned one.
        /// </summary>
        public int? PeriodId { get; set; }
        public Period? Period { get; set; }

        public ICollection<CompanyObjectiveOkrObjective> CompanyObjectiveOkrObjectives { get; set; } = [];
        public ICollection<OkrObjectiveUser> OkrObjectiveUsers { get; set; } = [];
        public ICollection<KeyResult> KeyResults { get; set; } = [];
        public ICollection<OkrObjectiveTransaction> OkrObjectiveTransactions { get; set; } = [];
    }
}
