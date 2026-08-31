using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// A long-lived credential that buys a new access token. Rotated on every
    /// use: the one presented is revoked and replaced, so a stolen token is
    /// useful only until its owner next refreshes.
    /// </summary>
    public class RefreshToken : BaseEntity
    {
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        /// <summary>
        /// SHA-256 of the token, never the token itself. Someone who reads this
        /// table cannot use what they find there to sign in.
        /// </summary>
        public string TokenHash { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedDate { get; set; }

        /// <summary>Set when the token is rotated away or the session is ended.</summary>
        public DateTime? RevokedDate { get; set; }

        public bool IsUsable(DateTime now) => RevokedDate is null && ExpiresAt > now;
    }
}
