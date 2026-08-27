using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class OkrObjectiveUser : BaseEntity
    {
        public int OkrObjectiveId { get; set; }
        public OkrObjective Objective { get; set; } = null!;

        public int? UserId { get; set; }
        public User? User { get; set; }
    }
}
