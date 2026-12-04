namespace OkrManagement.DataAccess.Extensions
{
    public enum DatabaseProvider
    {
        Sqlite,
        Postgres
    }

    public static class DatabaseProviders
    {
        /// <summary>
        /// Reads Database:Provider. SQLite when it is not set, so local runs and the
        /// tests need nothing; anything unknown is refused rather than guessed.
        /// </summary>
        public static DatabaseProvider Parse(string? value) => value?.Trim().ToLowerInvariant() switch
        {
            null or "" or "sqlite" => DatabaseProvider.Sqlite,
            "postgres" or "postgresql" or "npgsql" => DatabaseProvider.Postgres,
            _ => throw new InvalidOperationException(
                $"Database:Provider '{value}' is not supported. Use 'Sqlite' or 'Postgres'.")
        };

        /// <summary>
        /// The code writes both DateTime.Now and DateTime.UtcNow, and SQLite stores
        /// either as it is. Npgsql 6+ refuses to mix kinds in one column; its legacy
        /// mode keeps every DateTime a plain 'timestamp without time zone', which is
        /// what SQLite did. Must run before Npgsql is first used.
        /// </summary>
        public static void UsePostgresTimestamps() =>
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }
}
