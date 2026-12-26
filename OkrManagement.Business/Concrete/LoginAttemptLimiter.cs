using Microsoft.Extensions.Caching.Memory;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Business.Concrete
{
    /// <summary>
    /// Ten attempts per address in fifteen minutes, counted from the first one.
    /// Held in memory: a restart forgives, which is acceptable for slowing a guesser.
    /// </summary>
    public sealed class LoginAttemptLimiter : ILoginAttemptLimiter, IDisposable
    {
        public const int MaxAttempts = 10;
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

        // Bounded, so made-up addresses cannot fill the memory.
        private readonly MemoryCache _attempts = new(new MemoryCacheOptions { SizeLimit = 50_000 });
        private readonly Lock _gate = new();

        private sealed class Counter
        {
            public int Value { get; set; }
        }

        public bool TryBegin(string email)
        {
            var key = Key(email);

            lock (_gate)
            {
                if (!_attempts.TryGetValue(key, out Counter? counter) || counter is null)
                {
                    counter = new Counter();
                    _attempts.Set(key, counter, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = Window,
                        Size = 1
                    });
                }

                if (counter.Value >= MaxAttempts)
                {
                    return false;
                }

                counter.Value++;
                return true;
            }
        }

        public void Reset(string email) => _attempts.Remove(Key(email));

        public void Dispose() => _attempts.Dispose();

        private static string Key(string email) => email.Trim().ToLowerInvariant();
    }
}
