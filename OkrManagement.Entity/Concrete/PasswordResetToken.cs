using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// A single-use link that lets someone who forgot their password choose a
    /// new one. Sent by e-mail; whoever holds it can set the password, so it is
    /// short-lived and dies the first time it is used.
    /// </summary>
    public class PasswordResetToken : BaseEntity
    {
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        /// <summary>SHA-256 of the token. The token itself only ever exists in the e-mail.</summary>
        public string TokenHash { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedDate { get; set; }

        /// <summary>Set when the token is spent, or when a newer one replaces it.</summary>
        public DateTime? UsedDate { get; set; }

        public bool IsUsable(DateTime now) => UsedDate is null && ExpiresAt > now;
    }
}
