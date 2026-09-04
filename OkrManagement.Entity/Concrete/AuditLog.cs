using OkrManagement.Common.Enum;
using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// One record of something someone did. Append-only in practice: nothing in
    /// the application updates or deletes these rows.
    /// </summary>
    public class AuditLog : BaseEntity
    {
        /// <summary>Who acted. Null for actions taken without a signed-in caller.</summary>
        public int? ActorUserId { get; set; }

        /// <summary>
        /// The actor's e-mail as it was at the time. Kept as a snapshot so the
        /// record still names someone after that account is deleted.
        /// </summary>
        public string? ActorEmail { get; set; }

        public AuditAction Action { get; set; }

        /// <summary>What kind of record was touched, e.g. <c>User</c>.</summary>
        public string EntityType { get; set; } = null!;

        public int? EntityId { get; set; }

        /// <summary>Readable one-liner, written at the time of the action.</summary>
        public string Summary { get; set; } = null!;

        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Summary, actor and entity type folded for searching - see
        /// SearchNormalizer. Written once with the row; nothing edits a log entry.
        /// </summary>
        public string NormalizedSearch { get; set; } = string.Empty;
    }
}
