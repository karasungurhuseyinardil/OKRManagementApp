using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class OkrObjectiveTransaction : BaseEntity
    {
        public int OkrObjectiveId { get; set; }
        public OkrObjective Objective { get; set; } = null!;
        public string Content { get; set; } = null!;
        public int UpdatedByUserId { get; set; }
        public User UpdatedByUser { get; set; } = null!;
        public DateTime UpdatedDate { get; set; }
    }
}
