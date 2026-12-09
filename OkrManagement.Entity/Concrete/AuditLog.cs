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
        /// <summary>
        /// The company the action happened in; null for platform-wide actions an
        /// administrator took without picking a company. Only administrators see those.
        /// </summary>
        public int? CompanyId { get; set; }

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

        /// <summary>
        /// Readable one-liner in the default language, written at the time of
        /// the action. The fallback for rows recorded before the key was kept.
        /// </summary>
        public string Summary { get; set; } = null!;

        /// <summary>The summary's message key, worded when the log is read.</summary>
        public string? SummaryKey { get; set; }

        /// <summary>The names and counts inside the summary, as JSON.</summary>
        public string? SummaryArgs { get; set; }

        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Summary, actor and entity type folded for searching - see
        /// SearchNormalizer. Written once with the row; nothing edits a log entry.
        /// </summary>
        public string NormalizedSearch { get; set; } = string.Empty;
    }
}
