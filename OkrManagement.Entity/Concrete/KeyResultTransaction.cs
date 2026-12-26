using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class KeyResultTransaction : BaseEntity
    {
        public KeyResultTransaction()
        {
            UpdatedDate = DateTime.UtcNow;
            IsActive = true;
        }

        public int KeyResultId { get; set; }
        public KeyResult KeyResult { get; set; } = null!;
        public string Content { get; set; } = null!;
        public int StartingRate { get; set; }
        public int EndingRate { get; set; }

        /// <summary>The measured value checked in, when the key result has one.</summary>
        public decimal? Value { get; set; }
        public int? UpdatedByUserId { get; set; }
        public User? UpdatedByUser { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
}
