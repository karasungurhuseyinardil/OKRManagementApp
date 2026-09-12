using OkrManagement.Common.Enum;
using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// Something the application wants one person to know about. Always addressed
    /// to a single user; there is no broadcast.
    /// </summary>
    public class Notification : BaseEntity
    {
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public NotificationType Type { get; set; }

        /// <summary>
        /// What it says, in the language the application defaults to. Kept as
        /// the fallback for rows filed before the key was stored.
        /// </summary>
        public string Message { get; set; } = null!;

        /// <summary>
        /// The message key, so the sentence can be worded when it is read
        /// rather than when it was filed - the reader's language is not known
        /// until then.
        /// </summary>
        public string? MessageKey { get; set; }

        /// <summary>The values inside the message, as JSON. See MessageArgs.</summary>
        public string? MessageArgs { get; set; }

        /// <summary>Client route to open, e.g. <c>/pending-okrs</c>. Null when there is nowhere to go.</summary>
        public string? Link { get; set; }

        /// <summary>
        /// The record this is about. Together with Type and UserId it keeps a
        /// recurring job from filing the same notification twice.
        /// </summary>
        public int? ReferenceId { get; set; }

        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ReadDate { get; set; }
    }
}
