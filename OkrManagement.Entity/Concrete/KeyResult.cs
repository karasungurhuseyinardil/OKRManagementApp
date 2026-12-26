using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    public class KeyResult : BaseEntity
    {
        public string Title { get; set; } = null!;
        public int OwnerId { get; set; }
        public int OkrObjectiveId { get; set; }

        /// <summary>
        /// How much this key result counts towards its objective. Defaults to 1,
        /// which is what every key result written before weights existed carries,
        /// so equal weighting stays the behaviour until someone changes it.
        /// </summary>
        public int Weight { get; set; } = 1;
        public DateTime TargetDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public int? Progress { get; set; }

        /// <summary>
        /// What is being measured: from <see cref="StartValue"/> to
        /// <see cref="TargetValue"/>, now at <see cref="CurrentValue"/>. All three
        /// are set together or not at all; without them the key result is tracked
        /// as a plain percentage.
        /// </summary>
        public decimal? StartValue { get; set; }
        public decimal? TargetValue { get; set; }
        public decimal? CurrentValue { get; set; }

        /// <summary>What the values count, such as "%", "days" or "customers".</summary>
        public string? Unit { get; set; }
        public User Owner { get; set; } = null!;
        public OkrObjective OkrObjective { get; set; } = null!;

        public ICollection<KeyResultOkrObjective> KeyResultOkrObjectives { get; set; } = [];
        public ICollection<KeyResultTransaction> KeyResultTransactions { get; set; } = [];
    }
}