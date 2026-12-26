using System.Globalization;
using System.Security.Cryptography;

namespace OkrManagement.Common.Security
{
    /// <summary>
    /// Hashes and checks account passwords. The stored text names its algorithm
    /// and cost - <c>pbkdf2-sha512$iterations$salt$hash</c> - so the cost can be
    /// raised later without locking anyone out: an older hash still verifies, and
    /// <see cref="NeedsRehash"/> says when to replace it.
    /// </summary>
    public static class PasswordHasher
    {
        private const string Scheme = "pbkdf2-sha512";
        private const int Iterations = 210_000;
        private const int SaltSizeBytes = 16;
        private const int HashSizeBytes = 32;

        /// <summary>What the first format, <c>base64(salt):base64(hash)</c>, was made with.</summary>
        private const int LegacyIterations = 10_000;

        private static readonly byte[] DecoySalt = RandomNumberGenerator.GetBytes(SaltSizeBytes);

        public static string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
            var hash = Derive(password, salt, Iterations, HashAlgorithmName.SHA512);

            return string.Join('$', Scheme, Iterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt), Convert.ToBase64String(hash));
        }

        /// <summary>
        /// For an account nobody has chosen a password for yet: no password matches
        /// it, and it costs nothing to make, so a long import stays quick.
        /// </summary>
        public static string Unusable() => $"unset${Convert.ToHexString(RandomNumberGenerator.GetBytes(SaltSizeBytes))}";

        /// <summary>
        /// Takes as long when there is no usable hash - no such account, or no
        /// password chosen yet - so the time taken does not tell those apart.
        /// </summary>
        public static bool Verify(string password, string? storedHash)
        {
            if (!TryParse(storedHash, out var parsed))
            {
                Derive(password, DecoySalt, Iterations, HashAlgorithmName.SHA512);
                return false;
            }

            var actual = Derive(password, parsed.Salt, parsed.Iterations, parsed.Algorithm);

            // Constant-time comparison: a plain == leaks timing information.
            return CryptographicOperations.FixedTimeEquals(actual, parsed.Hash);
        }

        /// <summary>True for a hash made with an older format or a lower cost than today's.</summary>
        public static bool NeedsRehash(string? storedHash) =>
            TryParse(storedHash, out var parsed) &&
            (parsed.Algorithm != HashAlgorithmName.SHA512 || parsed.Iterations < Iterations);

        private static byte[] Derive(string password, byte[] salt, int iterations, HashAlgorithmName algorithm) =>
            Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, algorithm, HashSizeBytes);

        private readonly record struct Parsed(byte[] Salt, byte[] Hash, int Iterations, HashAlgorithmName Algorithm);

        private static bool TryParse(string? storedHash, out Parsed parsed)
        {
            parsed = default;
            if (string.IsNullOrEmpty(storedHash))
            {
                return false;
            }

            try
            {
                var parts = storedHash.Split('$');
                if (parts.Length == 4 && parts[0] == Scheme &&
                    int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) && iterations > 0)
                {
                    parsed = new Parsed(Convert.FromBase64String(parts[2]), Convert.FromBase64String(parts[3]),
                        iterations, HashAlgorithmName.SHA512);
                    return true;
                }

                var legacy = storedHash.Split(':');
                if (legacy.Length == 2)
                {
                    parsed = new Parsed(Convert.FromBase64String(legacy[0]), Convert.FromBase64String(legacy[1]),
                        LegacyIterations, HashAlgorithmName.SHA256);
                    return true;
                }
            }
            catch (FormatException)
            {
                // Not a hash this class wrote.
            }

            return false;
        }
    }
}
