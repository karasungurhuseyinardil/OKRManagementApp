using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// An OKR cycle, typically a quarter. Objectives belong to one, which is what
    /// lets a closed quarter stop competing for attention with the open one.
    /// </summary>
    public class Period : BaseEntity
    {
        public string Name { get; set; } = null!;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>
        /// The cycle new objectives land in and the views open on. Exactly one
        /// period carries this; PeriodManager moves it rather than letting two.
        /// </summary>
        public bool IsCurrent { get; set; }

        /// <summary>
        /// A finished cycle. Its objectives still read and still report; nothing
        /// writes to them, so a quarter that has been reviewed cannot change
        /// underneath the review.
        /// </summary>
        public bool IsClosed { get; set; }

        public ICollection<CompanyObjective> CompanyObjectives { get; set; } = [];
        public ICollection<OkrObjective> OkrObjectives { get; set; } = [];
    }
}
