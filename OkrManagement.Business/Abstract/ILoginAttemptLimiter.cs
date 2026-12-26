namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Slows down guessing one account's password. Counted per e-mail address,
    /// registered or not: behind the host's proxy the client address cannot be
    /// relied on, and refusing only known addresses would reveal which are known.
    /// </summary>
    public interface ILoginAttemptLimiter
    {
        /// <summary>Counts an attempt. False once the address has used up its attempts for now.</summary>
        bool TryBegin(string email);

        /// <summary>The owner proved themselves: start counting from zero again.</summary>
        void Reset(string email);
    }
}
