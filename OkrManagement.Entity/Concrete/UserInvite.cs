using OkrManagement.Core.Entities.Concrete;

namespace OkrManagement.Entity.Concrete
{
    /// <summary>
    /// An invitation e-mail owed to a user: the link that lets someone opened by
    /// an import, or invited again, choose their first password. Kept in the
    /// database so a restart, or the host putting the service to sleep, loses
    /// none; one row per user, reused when they are invited again.
    /// </summary>
    public class UserInvite : BaseEntity
    {
        /// <summary>Tries before an invitation is left as failed, to be sent again by hand.</summary>
        public const int MaxAttempts = 8;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        /// <summary>The language the e-mail is written in: whoever invited them chose it.</summary>
        public string Language { get; set; } = null!;

        public DateTime QueuedDate { get; set; }

        /// <summary>Not before this: set forward after a failure, or when the day's mail allowance is spent.</summary>
        public DateTime NextAttemptDate { get; set; }

        public int Attempts { get; set; }

        public DateTime? SentDate { get; set; }

        public string? LastError { get; set; }

        public bool IsPending => SentDate is null && Attempts < MaxAttempts;
    }
}
